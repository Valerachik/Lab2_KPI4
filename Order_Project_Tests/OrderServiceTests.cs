using Moq;
using Order_Project.Models;
using Order_Project.Services;
using Order_Project.Services.Intefraces;

namespace Order_Project_Tests
{
    public class OrderServiceTests
    {
        private readonly Mock<IInventoryService> _inventoryMock;
        private readonly Mock<IPaymentService> _paymentMock;
        private readonly Mock<INotificationService> _notificationMock;
        private readonly OrderService _service;

        public OrderServiceTests()
        {
            _inventoryMock = new Mock<IInventoryService>();
            _paymentMock = new Mock<IPaymentService>();
            _notificationMock = new Mock<INotificationService>();

            _service = new OrderService(_inventoryMock.Object, _paymentMock.Object, _notificationMock.Object);
        }

        /// <summary>
        /// Перевіряє, чи метод повертає замовлення з правильною назвою товару
        /// </summary>
        [Fact]
        public void CreateOrder_ValidData_ReturnsOrderWithExpectedProduct() 
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Laptop", 2)).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var result = _service.CreateOrder("Laptop", 2);

            // Assert
            Assert.Equal("Laptop", result.Product);
        }
        /// <summary>
        /// Перевіряє, що кожному новому замовленню присвоюється унікальний Id, відмінний від попереднього
        /// </summary>
        [Fact]
        public void CreateOrder_MultipleOrders_AssignsDifferentIds()
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock(It.IsAny<string>(), It.IsAny<int>())).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var firstOrder = _service.CreateOrder("Laptop", 1);
            var secondOrder = _service.CreateOrder("Phone", 2);

            // Assert
            Assert.NotEqual(firstOrder.Id, secondOrder.Id);
        }

        /// <summary>
        /// Перевіряє, що при успішному створенні замовлення метод повертає існуючий об'єкт
        /// </summary>
        [Fact]
        public void CreateOrder_ValidData_ReturnsNotNullOrder() 
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Monitor", 1)).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var result = _service.CreateOrder("Monitor", 1);

            // Assert
            Assert.NotNull(result);
        }

        /// <summary>
        /// Перевіряє, що при відсутності товару на складі викидається виняток InvalidOperationException
        /// </summary>
        [Fact]
        public void CreateOrder_OutOfStock_ThrowsInvalidOperationException() 
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Laptop", 10)).Returns(false);

            //Act
            Action act = () => _service.CreateOrder("Laptop", 10);

            //Assert
            Assert.Throws<InvalidOperationException>(act);
        }

        /// <summary>
        /// Перевіряє, що створене замовлення додається до загального списку замовлень сервісу
        /// </summary>
        [Fact]
        public void CreateOrder_ValidData_AddsOrderToOrdersList()
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Keyboard", 3)).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var createdOrder = _service.CreateOrder("Keyboard", 3);
            var allOrders = _service.GetOrders();

            // Assert
            Assert.Contains(createdOrder, allOrders);
        }

        /// <summary>
        /// Перевіряє, що під час фіналізації оплаченого замовлення сповіщення відправляється рівно один раз
        /// </summary>
        [Fact]
        public void CreateOrder_PaymentSucceeds_SendsConfirmationExactlyOnce() 
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Tablet", 1)).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            _service.CreateOrder("Tablet", 1);

            // Assert
            _notificationMock.Verify(n => n.SendConfirmation(It.IsAny<Order>()), Times.Exactly(1));
        }
        /// <summary>
        /// Перевіряє, що при відмові оплати товар повертається назад на склад через IncreaseStock.
        /// </summary>
        [Fact]
        public void CreateOrder_PaymentFails_ReturnsStockToInventory()
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Phone", 2)).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(false);

            // Act
            Action act = () => _service.CreateOrder("Phone", 2);

            // Assert
            Assert.Throws<InvalidOperationException>(act);
            _inventoryMock.Verify(i => i.IncreaseStock("Phone", 2), Times.Once);
        }

        /// <summary>
        /// Перевіряє, що при відмові оплати сповіщення про підтвердження замовлення не відправляється.
        /// </summary>
        [Fact]
        public void CreateOrder_PaymentFails_NeverSendsConfirmation()
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Phone", 2)).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(false);

            // Act
            Action act = () => _service.CreateOrder("Phone", 2);

            // Assert
            Assert.Throws<InvalidOperationException>(act);
            _notificationMock.Verify(n => n.SendConfirmation(It.IsAny<Order>()), Times.Never);
        }

        /// <summary>
        /// Перевіряє, що у сервіс сповіщень передається саме оплачене замовлення з очікуваним товаром.
        /// </summary>
        [Fact]
        public void CreateOrder_PaymentSucceeds_SendsConfirmationWithPaidOrder()
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Mouse", 2)).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            _service.CreateOrder("Mouse", 2);

            // Assert
            _notificationMock.Verify(n => n.SendConfirmation(It.Is<Order>(o => o.IsPaid && o.Product == "Mouse")));
        }

        /// <summary>
        /// Перевіряє, що кількість товару для існуючого замовлення оновлюється
        /// </summary>
        [Fact]
        public void UpdateOrder_ExistingOrderAndValidQuantity_ReturnsTrue() 
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(true);
            var order = _service.CreateOrder("Laptop", 1);

            // Act
            var result = _service.UpdateOrder(order.Id, 5);

            // Assert
            Assert.True(result);
        }

        /// <summary>
        /// Перевіряє, що оновлення замовлення з неіснуючим Id або кількістю менше чи рівною нулю повертає false.
        /// </summary>
        [Theory]
        [InlineData(999, 5)] 
        [InlineData(1, 0)]   
        [InlineData(1, -3)]  
        public void UpdateOrder_InvalidIdOrNonPositiveQuantity_ReturnsFalse(int orderId, int newQuantity)
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(true);
            _service.CreateOrder("Laptop", 1); 

            // Act
            var result = _service.UpdateOrder(orderId, newQuantity);

            // Assert
            Assert.False(result);
        }

        /// <summary>
        /// Перевіряє, що спроба видалити неіснуюче замовлення не є успішною
        /// </summary>
        [Fact]
        public void RemoveOrder_NonExistentId_ReturnsFalse() 
        {
            // Act
            var result = _service.RemoveOrder(999);

            // Assert
            Assert.False(result);
        }

        /// <summary>
        /// Перевіряє, що при видаленні існуючого замовлення викликається метод повернення товару на склад
        /// </summary>
        [Fact]
        public void RemoveOrder_ExistingOrder_CallsIncreaseStock() 
        {
            // Arrange
            _inventoryMock.Setup(i => i.CheckStock("Laptop", 2)).Returns(true);
            _paymentMock.Setup(p => p.ProcessPayment(It.IsAny<Order>())).Returns(true);
            var order = _service.CreateOrder("Laptop", 2);

            // Act
            _service.RemoveOrder(order.Id);

            // Assert
            _inventoryMock.Verify(i => i.IncreaseStock("Laptop", 2));
        }

        /// <summary>
        /// Перевіряє, що список замовлень щойно створеного сервісу є порожнім
        /// </summary>
        [Fact]
        public void GetOrders_WhenNoOrdersCreated_ReturnsEmptyList() 
        {
            // Act
            var orders = _service.GetOrders();

            // Assert
            Assert.Empty(orders);
        }
    
    }

}
