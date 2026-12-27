namespace Domain;

public class Biljka
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
    public string Vrsta { get; set; } = string.Empty;
    public string Lokacija { get; set; } = string.Empty;
    public int IntervalZalivanjaDana { get; set; }

    // Veza 1-N: jedna biljka ima vise zalivanja
    public List<Zalivanje> Zalivanja { get; set; } = [];
}
