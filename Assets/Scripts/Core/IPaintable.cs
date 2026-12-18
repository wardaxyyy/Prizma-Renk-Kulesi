/// <summary>
/// Boya topu çarptığında tepki veren her nesne bu arayüzü uygular.
/// PaintOrb hangi nesneye çarptığını bilmek zorunda kalmaz: platform yeniden boyanır,
/// testere yok olur. (Hafta 3: interface)
/// </summary>
public interface IPaintable
{
    void Paint(ColorType color);
}
