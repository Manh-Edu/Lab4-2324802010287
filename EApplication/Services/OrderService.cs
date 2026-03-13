using AutoMapper;
using Common.Events;
using E.Application.DTOs;
using E.Domain.Entities;
using E.Domain.Messaging;
using E.Domain.Repositories;
using E.Domain.Services;

namespace E.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IProductRepository _productRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly OrderDomainService _orderDomainService;
        private readonly ICustomerRepository _customerRepository;
        private readonly IMapper _mapper;
        private readonly IOrderEventPublisher _publisher;

        public OrderService(
            IProductRepository productRepository,
            IOrderRepository orderRepository,
             ICustomerRepository customerRepository,
            OrderDomainService orderDomainService,
            IOrderEventPublisher publisher,
            IMapper mapper)
        {
            _productRepository = productRepository;
            _orderRepository = orderRepository;
            _customerRepository = customerRepository;
            _orderDomainService = orderDomainService;
            _publisher = publisher;
            _mapper = mapper;
        }
        public async Task<int> PlaceOrderAsync(CreateOrderRequestDTO request)
        {
            var customer = await _customerRepository.GetByIdAsync(request.CustomerId);
            if (customer == null)
                throw new Exception($"Customer with Id {request.CustomerId} does not exist.");
            var shippingAddress = new Address(request.ShippingAddress.Street,
                            request.ShippingAddress.City,
                            request.ShippingAddress.State,
                            request.ShippingAddress.PostalCode,
                            request.ShippingAddress.Country);
            var order = new Order(request.CustomerId, shippingAddress);
            foreach (var item in request.Items)
            {
                var product = await _productRepository.GetByIdAsync(item.ProductId);
                if (product == null)
                    throw new Exception($"Product with Id {item.ProductId} not found.");
                order.AddItem(product, item.Quantity);
            }
            if (!_orderDomainService.CanPlaceOrder(customer, order.Items.ToList()))
                throw new Exception("Order cannot be placed due to domain validation failure.");
            await _orderRepository.AddAsync(order);

            #region Event Publishing to RabbitMQ

            var orderPlacedEvent = new OrderPlacedEvent
            {
                OrderId = order.Id,
                UserId = order.CustomerId,
                TotalAmount = order.TotalAmount,

                Items = order.Items.Select(i => new OrderItemLine
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                }).ToList()
            };

            await _publisher.PublishOrderPlacedAsync(orderPlacedEvent, Guid.NewGuid().ToString());

            #endregion

            return order.Id;
        }
        public async Task<OrderDTO?> GetOrderByIdAsync(int orderId)
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null) return null;
            return _mapper.Map<OrderDTO>(order);
        }
    }

    
}
