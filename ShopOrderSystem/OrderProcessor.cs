using System.Diagnostics.CodeAnalysis;

namespace ShopOrderSystem
{
    /// <summary>
    /// Рефакторинговая версия OrderProcessor с улучшенной структурой и читаемостью
    /// </summary>
    public class OrderProcessorRefactored
    {
        private readonly IDatabase _database;
        private readonly IEmailService _emailService;
        private const decimal EMAIL_THRESHOLD = 100m;

        /// <summary>
        /// Конструктор с проверкой зависимостей
        /// </summary>
        public OrderProcessorRefactored(IDatabase database, IEmailService emailService)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
        }

        /// <summary>
        /// Обрабатывает заказ с улучшенной структурой и обработкой ошибок
        /// </summary>
        public OrderProcessingResult ProcessOrder(Order order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            // Валидация заказа
            var validationResult = ValidateOrder(order);
            if (!validationResult.IsValid)
                return OrderProcessingResult.Failure(validationResult.ErrorMessage);

            try
            {
                // Основной процесс обработки
                ProcessOrderInternal(order);
                return OrderProcessingResult.Success();
            }
            catch (Exception ex)
            {
                // Детализированная обработка ошибок
                return OrderProcessingResult.Failure($"Order processing failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Основная логика обработки заказа, разделенная на четкие шаги
        /// </summary>
        private void ProcessOrderInternal(Order order)
        {
            EnsureDatabaseConnection();
            SaveOrderToDatabase(order);

            if (ShouldSendConfirmationEmail(order))
            {
                SendConfirmationEmail(order);
            }

            MarkOrderAsProcessed(order);
        }

        /// <summary>
        /// Валидация бизнес-правил заказа
        /// </summary>
        private OrderValidationResult ValidateOrder([NotNull] Order order)
        {
            if (order.TotalAmount <= 0)
                return OrderValidationResult.Invalid("Order total amount must be greater than zero");

            if (string.IsNullOrWhiteSpace(order.CustomerEmail))
                return OrderValidationResult.Invalid("Customer email is required");

            if (!IsValidEmail(order.CustomerEmail))
                return OrderValidationResult.Invalid("Invalid customer email format");

            return OrderValidationResult.Valid();
        }

        /// <summary>
        /// Проверка формата email
        /// </summary>
        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Обеспечение подключения к базе данных
        /// </summary>
        private void EnsureDatabaseConnection()
        {
            if (!_database.IsConnected)
            {
                _database.Connect();
            }
        }

        /// <summary>
        /// Сохранение заказа в базу данных
        /// </summary>
        private void SaveOrderToDatabase(Order order)
        {
            _database.Save(order);
        }

        /// <summary>
        /// Проверка условия отправки email подтверждения
        /// </summary>
        private bool ShouldSendConfirmationEmail(Order order)
        {
            return order.TotalAmount > EMAIL_THRESHOLD;
        }

        /// <summary>
        /// Отправка email подтверждения
        /// </summary>
        private void SendConfirmationEmail(Order order)
        {
            _emailService.SendOrderConfirmation(order.CustomerEmail, order.Id);
        }

        /// <summary>
        /// Пометка заказа как обработанного
        /// </summary>
        private void MarkOrderAsProcessed(Order order)
        {
            order.IsProcessed = true;
        }
    }

    /// <summary>
    /// Результат обработки заказа с детальной информацией
    /// </summary>
    public class OrderProcessingResult
    {
        public bool IsSuccess { get; }
        public string ErrorMessage { get; }
        public DateTime ProcessedAt { get; }

        private OrderProcessingResult(bool isSuccess, string errorMessage)
        {
            IsSuccess = isSuccess;
            ErrorMessage = errorMessage;
            ProcessedAt = DateTime.UtcNow;
        }

        public static OrderProcessingResult Success() => new OrderProcessingResult(true, string.Empty);
        public static OrderProcessingResult Failure(string errorMessage) => new OrderProcessingResult(false, errorMessage);
    }

    /// <summary>
    /// Результат валидации заказа
    /// </summary>
    public class OrderValidationResult
    {
        public bool IsValid { get; }
        public string ErrorMessage { get; }

        private OrderValidationResult(bool isValid, string errorMessage)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }

        public static OrderValidationResult Valid() => new OrderValidationResult(true, string.Empty);
        public static OrderValidationResult Invalid(string errorMessage) => new OrderValidationResult(false, errorMessage);
    }
}