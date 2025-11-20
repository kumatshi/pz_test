namespace ShopOrderSystem
{
    public interface IEmailService
    {
        void SendOrderConfirmation(string customerEmail, int orderId);
    }
}