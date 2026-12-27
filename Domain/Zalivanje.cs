namespace Domain;

public class Zalivanje
{
    // Nestandardno ime kljuca (nije Id) -> konfigurise se preko Fluent API HasKey()
    public int BrojZalivanja { get; set; }
    public DateTime DatumVreme { get; set; }
    public int KolicinaMl { get; set; }

    // Veza ka Biljci (Foreign Key)
    public int BiljkaId { get; set; }
    public Biljka? Biljka { get; set; }
}
