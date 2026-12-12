namespace VeterinerKlinigi.Constants;

// Tür serbest metin olsaydı "kedi", "Kedi", "KEDİ" ayrı türler gibi görünürdü.
// Sabit bir liste hem formdaki açılır listeyi hem de filtreyi tutarlı yapar.
public static class HayvanTurleri
{
    public static readonly string[] Tumu =
    {
        "Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Balık", "Sürüngen", "Diğer"
    };
}