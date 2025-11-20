using Moq;
using ShopOrderSystem;
using Xunit;

namespace ShopOrderSystem.Tests
{
    public class OrderProcessorRefactoredTests
    {
        private readonly Mock<IDatabase> _mockDatabase;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly OrderProcessorRefactored _orderProcessor;

        public OrderProcessorRefactoredTests()
        {
            _mockDatabase = new Mock<IDatabase>();
            _mockEmailService = new Mock<IEmailService>();
            _orderProcessor = new OrderProcessorRefactored(_mockDatabase.Object, _mockEmailService.Object);
        }

        [Fact]
        public void ProcessOrder_WhenOrderIsNull_ThrowsArgumentNullException()
        {
            Order order = null;
            var exception = Assert.Throws<ArgumentNullException>(() => _orderProcessor.ProcessOrder(order));
            Assert.Equal("order", exception.ParamName);
        }

        [Fact]
        public void ProcessOrder_WhenOrderIsValid_ReturnsSuccessResult()
        {
            var order = new Order { TotalAmount = 50, CustomerEmail = "test@example.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            var result = _orderProcessor.ProcessOrder(order);
            Assert.True(result.IsSuccess);
            Assert.True(string.IsNullOrEmpty(result.ErrorMessage));
            Assert.True(order.IsProcessed);
            _mockDatabase.Verify(db => db.Save(order), Times.Once);
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountIsZero_ReturnsFailureResult()
        {
            var order = new Order { TotalAmount = 0, CustomerEmail = "test@example.com" };
            var result = _orderProcessor.ProcessOrder(order);
            Assert.False(result.IsSuccess);
            Assert.Equal("Order total amount must be greater than zero", result.ErrorMessage);
            Assert.False(order.IsProcessed);
            _mockDatabase.Verify(db => db.Save(It.IsAny<Order>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountIsNegative_ReturnsFailureResult()
        {
            var order = new Order { TotalAmount = -50, CustomerEmail = "test@example.com" };

            var result = _orderProcessor.ProcessOrder(order);

            Assert.False(result.IsSuccess);
            Assert.Equal("Order total amount must be greater than zero", result.ErrorMessage);
            Assert.False(order.IsProcessed);
        }

        [Fact]
        public void ProcessOrder_WhenCustomerEmailIsInvalid_ReturnsFailureResult()
        {
            var order = new Order { TotalAmount = 50, CustomerEmail = "invalid-email" };

            var result = _orderProcessor.ProcessOrder(order);
            Assert.False(result.IsSuccess);
            Assert.Equal("Invalid customer email format", result.ErrorMessage);
            Assert.False(order.IsProcessed);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseNotConnected_ConnectsToDatabase()
        {
            var order = new Order { TotalAmount = 50, CustomerEmail = "test@example.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(false);

            var result = _orderProcessor.ProcessOrder(order);

            _mockDatabase.Verify(db => db.Connect(), Times.Once);
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountOver100_SendsEmailConfirmation()
        {
            var order = new Order { TotalAmount = 150, CustomerEmail = "test@example.com", Id = 1 };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            var result = _orderProcessor.ProcessOrder(order);

            _mockEmailService.Verify(email => email.SendOrderConfirmation("test@example.com", 1), Times.Once);
            Assert.True(result.IsSuccess);
            Assert.True(order.IsProcessed);
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountExactly100_DoesNotSendEmail()
        {
            var order = new Order { TotalAmount = 100, CustomerEmail = "test@example.com", Id = 1 };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            var result = _orderProcessor.ProcessOrder(order);

            _mockEmailService.Verify(email => email.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
            Assert.True(result.IsSuccess);
            Assert.True(order.IsProcessed);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseSaveFails_ReturnsFailureResult()
        {
            var order = new Order { TotalAmount = 50, CustomerEmail = "test@example.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);
            _mockDatabase.Setup(db => db.Save(It.IsAny<Order>())).Throws(new Exception("Database connection failed"));
            var result = _orderProcessor.ProcessOrder(order);
            Assert.False(result.IsSuccess);
            Assert.Contains("Order processing failed", result.ErrorMessage);
            Assert.False(order.IsProcessed);
        }

        [Fact]
        public void ProcessOrder_WhenEmailServiceFails_ReturnsFailureResult()
        {
            var order = new Order { TotalAmount = 150, CustomerEmail = "test@example.com", Id = 1 };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);
            _mockEmailService.Setup(email => email.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()))
                           .Throws(new Exception("SMTP server unavailable"));

            var result = _orderProcessor.ProcessOrder(order);
            Assert.False(result.IsSuccess);
            Assert.Contains("Order processing failed", result.ErrorMessage);
            Assert.False(order.IsProcessed);
        }
    }
}