using E.Application.DTOs;
using E.Domain.Entities;

namespace E.Application.Services
{

    public interface IOrderService
    {

        Task<int> PlaceOrderAsync(CreateOrderRequestDTO orderRequest);
        Task<OrderDTO?> GetOrderByIdAsync(int orderId);
    }
}