using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. OpenAPI, ProblemDetails i DbContext u DI kontejneru
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<BiljkeContext>();

var app = builder.Build();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Dodatni zahtev: Middleware za logovanje HTTP metode, putanje i statusnog koda
app.Use(async (context, next) =>
{
    await next(); // Mora PRE ispisa, jer se StatusCode formira tek nakon izvrsenja zahteva
    Console.WriteLine($"{context.Request.Method} {context.Request.Path} {context.Response.StatusCode}");
});

app.UseHttpsRedirection();

// 1. Prikaz i pretraga biljaka (0, 1 ili 2 kriterijuma)
app.MapGet("/biljke", async (string? naziv, string? vrsta, BiljkeContext db) =>
{
    var query = db.Biljke.AsQueryable();

    if (!string.IsNullOrWhiteSpace(naziv))
        query = query.Where(b => b.Naziv.Contains(naziv));

    if (!string.IsNullOrWhiteSpace(vrsta))
        query = query.Where(b => b.Vrsta.Contains(vrsta));

    var rezultat = await query
        .Select(b => new
        {
            b.Id,
            b.Naziv,
            b.Vrsta,
            b.Lokacija,
            b.IntervalZalivanjaDana,
            UkupanBrojZalivanja = b.Zalivanja.Count,
            DatumPoslednjegZalivanja = b.Zalivanja
                .OrderByDescending(z => z.DatumVreme)
                .Select(z => (DateTime?)z.DatumVreme)
                .FirstOrDefault()
        })
        .ToListAsync();

    return Results.Ok(rezultat);
});

// Pomocni endpoint: detalji jedne biljke sa sortiranim zalivanjima
app.MapGet("/biljke/{id:int}", async (int id, BiljkeContext db) =>
{
    var biljka = await db.Biljke
        .Include(b => b.Zalivanja)
        .FirstOrDefaultAsync(b => b.Id == id);

    if (biljka is null)
        return Results.NotFound($"Biljka sa ID = {id} nije pronadjena.");

    return Results.Ok(new
    {
        biljka.Id,
        biljka.Naziv,
        biljka.Vrsta,
        biljka.Lokacija,
        biljka.IntervalZalivanjaDana,
        Zalivanja = biljka.Zalivanja
            .OrderByDescending(z => z.DatumVreme)
            .Select(z => new
            {
                z.BrojZalivanja,
                z.DatumVreme,
                z.KolicinaMl
            })
    });
});

// 2. Dodavanje nove biljke
app.MapPost("/biljke", async (Biljka novaBiljka, BiljkeContext db) =>
{
    List<string> greske = [];

    if (string.IsNullOrWhiteSpace(novaBiljka.Naziv))
        greske.Add("Naziv biljke je obavezan.");

    if (string.IsNullOrWhiteSpace(novaBiljka.Vrsta))
        greske.Add("Vrsta biljke je obavezna.");

    if (string.IsNullOrWhiteSpace(novaBiljka.Lokacija))
        greske.Add("Lokacija biljke je obavezna.");

    if (novaBiljka.IntervalZalivanjaDana <= 0)
        greske.Add("Interval zalivanja mora biti veci od 0 dana.");

    if (greske.Count > 0)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Nevalidna biljka",
            detail: string.Join("; ", greske));
    }

    bool postoji = await db.Biljke.AnyAsync(b =>
        b.Naziv.ToLower() == novaBiljka.Naziv.ToLower() &&
        b.Vrsta.ToLower() == novaBiljka.Vrsta.ToLower());

    if (postoji)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Nevalidna biljka",
            detail: "Biljka sa istim nazivom i vrstom vec postoji.");
    }

    db.Biljke.Add(novaBiljka);
    await db.SaveChangesAsync();

    return Results.Created($"/biljke/{novaBiljka.Id}", novaBiljka);
});

// 3. Zalivanje vise biljaka odjednom (all-or-nothing)
app.MapPost("/zalivanja", async (List<Zalivanje> zalivanja, BiljkeContext db) =>
{
    if (zalivanja.Count == 0)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Nevalidan zahtev",
            detail: "Lista zalivanja ne sme biti prazna.");
    }

    List<string> greske = [];

    // 1. Validacija kolicine i vremena (zalivanje ne moze biti u buducnosti)
    foreach (var z in zalivanja)
    {
        if (z.KolicinaMl <= 0)
            greske.Add($"Biljka {z.BiljkaId}: kolicina vode mora biti veca od 0 ml.");

        if (z.DatumVreme > DateTime.Now)
            greske.Add($"Biljka {z.BiljkaId}: datum i vreme zalivanja ne smeju biti u buducnosti.");
    }

    // 2. Provera duplikata biljke u istom zahtevu
    var duplikati = zalivanja
        .GroupBy(z => z.BiljkaId)
        .Where(g => g.Count() > 1);

    foreach (var d in duplikati)
        greske.Add($"Biljka sa ID = {d.Key} se pojavljuje vise puta u zahtevu.");

    if (greske.Count > 0)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Nevalidan zahtev",
            detail: string.Join("; ", greske));
    }

    // 3. Provera da li sve navedene biljke postoje u bazi
    var trazeniIdjevi = zalivanja.Select(z => z.BiljkaId).Distinct().ToList();
    var postojeciIdjevi = await db.Biljke
        .Where(b => trazeniIdjevi.Contains(b.Id))
        .Select(b => b.Id)
        .ToListAsync();

    var nepostojeci = trazeniIdjevi.Except(postojeciIdjevi).ToList();
    if (nepostojeci.Count > 0)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Biljke nisu pronadjene",
            detail: $"Ne postoje biljke sa ID: {string.Join(", ", nepostojeci)}.");
    }

    // 4. Transakcioni upis (SaveChangesAsync se po defaultu izvrsava u transakciji)
    try
    {
        // U slucaju da klijent nije poslao objekat Biljka, ne diramo ga
        foreach (var z in zalivanja)
            z.Biljka = null;

        db.Zalivanja.AddRange(zalivanja);
        await db.SaveChangesAsync();

        return Results.StatusCode(StatusCodes.Status201Created);
    }
    catch (Exception ex)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status500InternalServerError,
            title: "Doslo je do greske na serveru",
            detail: ex.Message);
    }
});

// 4. Biljke koje treba zaliti danas
app.MapGet("/biljke/za-zalivanje", async (BiljkeContext db) =>
{
    var danas = DateTime.Today;

    // Izvlacimo projekciju iz baze (1 SQL upit), pa racunamo kasnjenje u memoriji
    // da izbegnemo EF Core translation probleme sa DateTime? + AddDays + .Date
    var biljke = await db.Biljke
        .Select(b => new
        {
            b.Id,
            b.Naziv,
            b.Vrsta,
            b.Lokacija,
            b.IntervalZalivanjaDana,
            DatumPoslednjegZalivanja = b.Zalivanja
                .OrderByDescending(z => z.DatumVreme)
                .Select(z => (DateTime?)z.DatumVreme)
                .FirstOrDefault()
        })
        .ToListAsync();

    var zaZalivanje = biljke
        .Where(b => b.DatumPoslednjegZalivanja is null
            || b.DatumPoslednjegZalivanja.Value.Date.AddDays(b.IntervalZalivanjaDana) <= danas)
        .Select(b =>
        {
            DateTime? sledece = b.DatumPoslednjegZalivanja?.Date.AddDays(b.IntervalZalivanjaDana);
            int? kasnjenjeDana = sledece is null ? null : (danas - sledece.Value).Days;

            return new
            {
                b.Id,
                b.Naziv,
                b.Vrsta,
                b.Lokacija,
                b.IntervalZalivanjaDana,
                b.DatumPoslednjegZalivanja,
                SledeceZalivanje = sledece,
                KasnjenjeDana = kasnjenjeDana
            };
        })
        // Nikad zalivene prvo, zatim one koje najduze kasne
        .OrderBy(b => b.KasnjenjeDana.HasValue)
        .ThenByDescending(b => b.KasnjenjeDana)
        .ToList();

    return Results.Ok(zaZalivanje);
});

// 5. Brisanje biljke (kaskadno brise i sva njena zalivanja zahvaljujuci Fluent API)
app.MapDelete("/biljke/{id:int}", async (int id, BiljkeContext db) =>
{
    var biljka = await db.Biljke.FindAsync(id);
    if (biljka is null)
        return Results.NotFound($"Biljka sa ID = {id} nije pronadjena.");

    db.Biljke.Remove(biljka);
    await db.SaveChangesAsync();

    return Results.NoContent();
});

app.Run();
