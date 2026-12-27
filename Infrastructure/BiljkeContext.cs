using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public class BiljkeContext : DbContext
{
    public BiljkeContext() { }

    public BiljkeContext(DbContextOptions<BiljkeContext> options) : base(options) { }

    public DbSet<Biljka> Biljke => Set<Biljka>();
    public DbSet<Zalivanje> Zalivanja => Set<Zalivanje>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer(
            @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BiljkeDB;Integrated Security=True;Trust Server Certificate=True;");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Biljka>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Naziv).IsRequired();
            entity.Property(b => b.Vrsta).IsRequired();
            entity.Property(b => b.Lokacija).IsRequired();
        });

        modelBuilder.Entity<Zalivanje>(entity =>
        {
            entity.HasKey(z => z.BrojZalivanja);

            // Veza 1-N: brisanje biljke kaskadno brise sva njena zalivanja
            entity.HasOne(z => z.Biljka)
                  .WithMany(b => b.Zalivanja)
                  .HasForeignKey(z => z.BiljkaId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Seed podaci (uvek eksplicitni kljucevi i fiksni datumi, nikad DateTime.Now)
        modelBuilder.Entity<Biljka>().HasData(
            new Biljka
            {
                Id = 1,
                Naziv = "Monstera",
                Vrsta = "Tropska",
                Lokacija = "Dnevna soba",
                IntervalZalivanjaDana = 7
            },
            new Biljka
            {
                Id = 2,
                Naziv = "Fikus",
                Vrsta = "Sobna",
                Lokacija = "Spavaca soba",
                IntervalZalivanjaDana = 5
            },
            new Biljka
            {
                Id = 3,
                Naziv = "Bosiljak",
                Vrsta = "Zacinska",
                Lokacija = "Kuhinja",
                IntervalZalivanjaDana = 2
            },
            new Biljka
            {
                Id = 4,
                Naziv = "Kaktus",
                Vrsta = "Sukulent",
                Lokacija = "Terasa",
                IntervalZalivanjaDana = 14
            }
        );

        modelBuilder.Entity<Zalivanje>().HasData(
            // Monstera (interval 7 dana): poslednje 15.12.2026 -> kasni (treba zaliti)
            new Zalivanje
            {
                BrojZalivanja = 100,
                BiljkaId = 1,
                DatumVreme = new DateTime(2026, 12, 8, 9, 0, 0),
                KolicinaMl = 400
            },
            new Zalivanje
            {
                BrojZalivanja = 101,
                BiljkaId = 1,
                DatumVreme = new DateTime(2026, 12, 15, 9, 30, 0),
                KolicinaMl = 450
            },
            // Fikus (interval 5 dana): poslednje 26.12.2026 -> sledece 31.12.2026 (ne treba zaliti)
            new Zalivanje
            {
                BrojZalivanja = 102,
                BiljkaId = 2,
                DatumVreme = new DateTime(2026, 12, 26, 10, 0, 0),
                KolicinaMl = 300
            },
            // Bosiljak (interval 2 dana): poslednje 24.12.2026 -> sledece 26.12.2026 (treba zaliti)
            new Zalivanje
            {
                BrojZalivanja = 103,
                BiljkaId = 3,
                DatumVreme = new DateTime(2026, 12, 24, 8, 0, 0),
                KolicinaMl = 150
            }
            // Kaktus (Id = 4) namerno nema zalivanja -> takodje treba zaliti
        );
    }
}
