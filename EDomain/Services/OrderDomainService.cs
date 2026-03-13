using E.Domain.Entities;
namespace E.Domain.Services
{
    public class OrderDomainService
    {
        public bool CanPlaceOrder(Customer customer, List<OrderItem> items)
        {
            return customer != null && items != null && items.Count > 0;
        }
    }
}