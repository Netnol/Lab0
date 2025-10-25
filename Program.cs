using System;
using System.Collections.Generic;
using System.Linq;

public class Program
{
    public static void Main()
    {
        VendingMachine vendingMachine = new VendingMachine();
        vendingMachine.Start();
    }
}

public class VendingMachine
{
    private static readonly List<int> NominalCoins = new List<int> { 1, 2, 5, 10 }; //монеты
    private static readonly Dictionary<int, Coin> Coins = NominalCoins.ToDictionary(coin => coin, coin => new Coin(coin));
    private const string Password = "admin";
    private const int ExitChoice = 0;

    private List<Product> _products;
    private int _balance;
    private Dictionary<Coin, int> _vendingMachineCoins;
    private int _vendingMachineMoney;
    private bool _isAdminMode;

    public VendingMachine()
    {
        _products = new List<Product>
        {
            new Product("Кола", 50, 10),
            new Product("Чипсы", 30, 5),
            new Product("Вода", 20, 8),
            new Product("Сода", 40, 7),
            new Product("Фанта", 60, 3)
        };
        
        _balance = 0;
        _vendingMachineCoins = Coins.ToDictionary(coins => coins.Value, coin => 20);// Начальное количество монет для сдачи
        
        _vendingMachineMoney = 0;
        _isAdminMode = false;
    }

    public void Start()
    {
        Console.WriteLine("Добро пожаловать в автомат!");
        Run();
    }

    public void Run()
    {
        while (true)
        {
            Console.WriteLine("\nВаш баланс: " + _balance + " руб.");
            Console.WriteLine("Пожалуйста, выберите действие:");
            Console.WriteLine("1. Войти в режим администратора");
            Console.WriteLine("2. Купить товар");
            Console.WriteLine("3. Вставить деньги");
            Console.WriteLine("4. Вернуть деньги");
            
            if (_isAdminMode)
            {
                Console.WriteLine("5. Добавить товар");
                Console.WriteLine("6. Удалить товар");
                Console.WriteLine("7. Собрать деньги");
                Console.WriteLine("8. Внести деньги в автомат");
                Console.WriteLine("9. Выйти из режима администратора");
            }
            
            Console.WriteLine(ExitChoice + ". Выйти из программы");

            int choice;
            while (!int.TryParse(Console.ReadLine(), out choice))
            {
                Console.WriteLine("Пожалуйста, введите число.");
            }

            if (choice == ExitChoice)
            {
                Console.WriteLine("Выход из программы.");
                break;
            }

            HandleUserChoice(choice);
        }
    }

    private void HandleUserChoice(int choice)
    {
        switch (choice)
        {
            case 1:
                CheckAdminMode();
                break;
            case 2:
                ListProducts();
                break;
            case 3:
                InsertMoney();
                break;
            case 4:
                GiveChange();
                break;
            case 5 when _isAdminMode:
                AddProduct();
                break;
            case 6 when _isAdminMode:
                RemoveProduct();
                break;
            case 7 when _isAdminMode:
                CollectMoney();
                break;
            case 8 when _isAdminMode:
                AddMoney();
                break;
            case 9 when _isAdminMode:
                ExitAdminMode();
                break;
            default:
                Console.WriteLine("Неверный выбор. Пожалуйста, выберите действие.");
                break;
        }
    }

    private void ExitAdminMode()
    {
        _isAdminMode = false;
        Console.WriteLine("Вы вышли из режима администратора.");
    }

    private void CheckAdminMode()
    {
        Console.Write("Введите пароль администратора: ");
        string password = Console.ReadLine() ?? string.Empty;
        
        if (password == Password)
        {
            _isAdminMode = true;
            Console.WriteLine("Вы вошли в режим администратора.");
        }
        else
        {
            Console.WriteLine("Неверный пароль.");
        }
    }

    private void AvailableProducts()
    {
        Console.WriteLine("\nДоступные товары:");
        for (int i = 0; i < _products.Count; i++)
        {
            Product product = _products[i];
            Console.WriteLine(i + ". " + product.GetName() + 
                                " - цена: " + product.GetPrice() + " руб. - количество: " + 
                                product.GetStock() + " шт.");
        }
    }

    private void ListProducts()
    {
        AvailableProducts();
        Console.Write("Выберите товары, которые хотите купить в формате <номер товара>:<количество>, например 1:2 2:1 (или 0 для отмены): ");
        
        string input = Console.ReadLine() ?? string.Empty;
        if (input == ExitChoice.ToString() || string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        string[] items = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        int totalCost = 0;
        List<(int productId, int quantity)> purchaseList = new List<(int, int)>();

        foreach (string item in items)
        {
            if (!ValidateProductItemFormat(item, out int productId, out int quantity))
            {
                return;
            }

            if (!ValidateProductSelection(productId, quantity, out Product product))
            {
                return;
            }

            totalCost += product.GetPrice() * quantity;
            purchaseList.Add((productId, quantity));
        }

        Console.WriteLine("Итого к оплате: " + totalCost + " руб.");

        if (!ConfirmPurchase())
        {
            Console.WriteLine("Покупка отменена пользователем.");
            return;
        }

        ProcessPayment(totalCost, purchaseList);
    }

    private bool ValidateProductItemFormat(string item, out int productId, out int quantity)
    {
        productId = 0;
        quantity = 0;
        
        string[] parts = item.Split(':');
        if (parts.Length != 2)
        {
            Console.WriteLine("Неверный формат ввода. '" + item + "' не соответствует формату <номер товара>:<количество>.");
            return false;
        }

        if (!int.TryParse(parts[0], out productId) || !int.TryParse(parts[1], out quantity))
        {
            Console.WriteLine("Неверный формат числа. '" + item + "' содержит недопустимые значения.");
            return false;
        }

        if (quantity < 0)
        {
            Console.WriteLine("Количество товара не может быть отрицательным: " + quantity);
            return false;
        }

        return true;
    }

    private bool ValidateProductSelection(int productId, int quantity, out Product product)
    {
        product = null;
        
        if (productId < 0 || productId >= _products.Count)
        {
            Console.WriteLine("Неверный номер товара: " + productId);
            return false;
        }

        product = _products[productId];
        if (product.GetStock() < quantity)
        {
            Console.WriteLine("Недостаточно товара: " + product.GetName() + 
                                " - " + product.GetStock() + " шт. доступно, вы хотите купить " +
                                quantity + " шт.");
            return false;
        }

        return true;
    }

    private bool ConfirmPurchase()
    {
        Console.Write("Введите 1, чтобы подтвердить покупку, или что-то другое для отмены: ");
        string input = Console.ReadLine()?.Trim() ?? string.Empty;
        return input == "1";
    }

    private void ProcessPayment(int totalCost, List<(int productId, int quantity)> purchaseList)
    {
        while (totalCost > _balance)
        {
            Console.WriteLine("Недостаточно средств. У вас " + _balance + " руб., требуется " + totalCost + " руб.");
            if (!RequestBalanceTopUp())
            {
                Console.WriteLine("Покупка отменена из-за недостатка средств.");
                return;
            }
        }

        CompletePurchase(totalCost, purchaseList);
    }

    private bool RequestBalanceTopUp()
    {
        Console.Write("Пополнить баланс? (да/нет): ");
        return GetYesNoInput();
    }

    private void CompletePurchase(int totalCost, List<(int productId, int quantity)> purchaseList)
    {
        _balance -= totalCost;
        Console.WriteLine("Оплата прошла успешно.");
        
        foreach ((int productId, int quantity) purchase in purchaseList)
        {
            _products[purchase.productId].Sell(purchase.quantity);
        }

        Console.WriteLine("Покупка прошла успешно.");
        GiveChange();
    }

    private void InsertMoney()
    {
        string input = GetUserInput("Внесите монеты в формате <номинал>:<количество>, например 1:2 5:1 (или 0 для отмены): ");
        
        if (input == ExitChoice.ToString())
        {
            return;
        }

        Dictionary<Coin, int> coinCounts = ParseCoinInput(input);
        if (coinCounts == null)
        {
            return; // Ошибка валидации внутри ParseCoinInput
        }

        int total = CalculateTotal(coinCounts);
        Console.WriteLine("Итого внесено: " + total + " руб.");

        UpdateMachineCoins(coinCounts);
        _vendingMachineMoney += total;
        _balance += total;
    }

    private void AddMoney()
    {
        string input = GetUserInput("Внесите монеты в автомат в формате <номинал>:<количество>, например 1:2 5:1 (или 0 для отмены): ");
        
        if (input == ExitChoice.ToString())
        {
            return;
        }

        Dictionary<Coin, int> coinCounts = ParseCoinInput(input);
        if (coinCounts == null)
        {
            return; // Ошибка валидации внутри ParseCoinInput
        }

        int total = CalculateTotal(coinCounts);
        Console.WriteLine("Итого внесено в автомат: " + total + " руб.");

        UpdateMachineCoins(coinCounts);
        _vendingMachineMoney += total;
    }

    private void CollectMoney()
    {
        Console.WriteLine("Собранные деньги: " + _vendingMachineMoney + " руб.");
        DisplayCoins(_vendingMachineCoins);

        string input = GetUserInput("Какие монеты вы хотите собрать? Формат <номинал>:<количество>, например 1:2 5:1 (или 0 для отмены): ");
        
        if (input == ExitChoice.ToString())
        {
            return;
        }

        Dictionary<Coin, int> coinCounts = ParseCoinInput(input);
        if (coinCounts == null)
        {
            return; // Ошибка валидации внутри ParseCoinInput
        }

        if (!ValidateSufficientCoins(coinCounts))
        {
            Console.WriteLine("Деньги не собраны");
            return;
        }

        ProcessMoneyCollection(coinCounts);
    }

    private bool ValidateSufficientCoins(Dictionary<Coin, int> coinCounts)
    {
        foreach (KeyValuePair<Coin, int> kvp in coinCounts)
        {
            Coin coin = kvp.Key;
            int requestedCount = kvp.Value;
            
            if (_vendingMachineCoins[coin] < requestedCount)
            {
                Console.WriteLine("Недостаточно монет номиналом " + coin.GetValue() + " руб. Доступно: " + 
                    _vendingMachineCoins[coin] + ", запрошено: " + requestedCount);
                return false;
            }
        }
        return true;
    }

    private void ProcessMoneyCollection(Dictionary<Coin, int> coinCounts)
    {
        int total = CalculateTotal(coinCounts);
        
        foreach (KeyValuePair<Coin, int> kvp in coinCounts)
        {
            _vendingMachineCoins[kvp.Key] -= kvp.Value;
        }
        
        _vendingMachineMoney -= total;
        Console.WriteLine("Итого собрано: " + total + " руб.");
    }

    private void AddProduct()
    {
        AvailableProducts();
        Console.Write("Выберите товары, которые хотите добавить в формате <название>:<количество>, например Сок:2 Шоколад:1 (или 0 для отмены): ");
        
        string input = Console.ReadLine() ?? string.Empty;
        if (input == ExitChoice.ToString() || string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        string[] items = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (string item in items)
        {
            if (!ValidateProductAdditionFormat(item, out string productName, out int quantity))
            {
                return;
            }

            ProcessProductAddition(productName, quantity);
        }
    }

    private bool ValidateProductAdditionFormat(string item, out string productName, out int quantity)
    {
        productName = string.Empty;
        quantity = 0;
        
        string[] parts = item.Split(':');
        if (parts.Length != 2)
        {
            Console.WriteLine("Неверный формат ввода. '" + item + "' не соответствует формату <название>:<количество>.");
            return false;
        }

        productName = parts[0];
        if (!int.TryParse(parts[1], out quantity) || quantity < 0)
        {
            Console.WriteLine("Неверное количество товара: " + parts[1]);
            return false;
        }

        return true;
    }

    private void ProcessProductAddition(string productName, int quantity)
    {
        Product existingProduct = GetProductByName(productName);
        if (existingProduct != null)
        {
            existingProduct.Restock(quantity);
            Console.WriteLine("Добавлено " + quantity + " шт. товара '" + existingProduct.GetName() + 
                             "'. Всего: " + existingProduct.GetStock() + " шт.");
        }
        else
        {
            AddNewProduct(productName, quantity);
        }
    }

    private void AddNewProduct(string productName, int quantity)
    {
        Console.WriteLine("Товар '" + productName + "' не существует. Добавить новый товар? (да/нет): ");
        if (GetYesNoInput())
        {
            Console.Write("Введите стоимость для '" + productName + "': ");
            int price = GetPositiveIntInput();

            _products.Add(new Product(productName, price, quantity));
            Console.WriteLine("Добавлен новый товар '" + productName + 
                             "', цена: " + price + " руб., количество: " + quantity + " шт.");
        }
    }

    private void RemoveProduct()
    {
        AvailableProducts();
        Console.Write("Выберите товары, которые хотите удалить в формате <номер>:<количество>, например 0:2 1:1 (или 0 для отмены): ");
        
        string input = Console.ReadLine() ?? string.Empty;
        if (input == ExitChoice.ToString() || string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        string[] items = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (string item in items)
        {
            if (!ValidateProductRemovalFormat(item, out int productId, out int quantity))
            {
                return;
            }

            ProcessProductRemoval(productId, quantity);
        }
    }

    private bool ValidateProductRemovalFormat(string item, out int productId, out int quantity)
    {
        productId = 0;
        quantity = 0;
        
        string[] parts = item.Split(':');
        if (parts.Length != 2)
        {
            Console.WriteLine("Неверный формат ввода. '" + item + "' не соответствует формату <номер>:<количество>.");
            return false;
        }

        if (!int.TryParse(parts[0], out productId) || !int.TryParse(parts[1], out quantity))
        {
            Console.WriteLine("Неверный формат числа. '" + item + "' содержит недопустимые значения.");
            return false;
        }

        if (quantity < 0)
        {
            Console.WriteLine("Количество товара не может быть отрицательным: " + quantity);
            return false;
        }

        return true;
    }

    private void ProcessProductRemoval(int productId, int quantity)
    {
        Product product = GetProductById(productId);
        if (product == null)
        {
            Console.WriteLine("Неверный номер товара: " + productId);
            return;
        }

        if (product.GetStock() < quantity)
        {
            Console.WriteLine("Недостаточно товара: " + product.GetName() + 
                             " - " + product.GetStock() + " шт. доступно, вы хотите удалить " + 
                             quantity + " шт.");
            return;
        }

        product.Sell(quantity);
        Console.WriteLine("Удалено " + quantity + " шт. товара '" + product.GetName() + 
                         "' - осталось: " + product.GetStock() + " шт.");
    }

    private void GiveChange()
    {
        int changeAmount = _balance;
        Console.WriteLine("Ваша сдача: " + changeAmount + " руб.");

        // Попытка выдать сдачу, начиная с самых крупных монет
        // ReSharper disable once AssignNullToNotNullAttribute
        foreach (int coinValue in NominalCoins.AsEnumerable().Reverse())
        {
            Coin coin = Coins[coinValue];
            while (changeAmount >= coinValue && _vendingMachineCoins[coin] > 0)
            {
                changeAmount -= coinValue;
                _vendingMachineCoins[coin]--;
                _vendingMachineMoney -= coinValue;
            }
        }

        if (changeAmount > 0)
        {
            Console.WriteLine("Мы не можем выдать сдачу " + changeAmount + 
                             " руб. из-за недостатка монет нужного номинала.");
            _balance = changeAmount; // Сохраняем остаток на балансе
        }
        else
        {
            Console.WriteLine("Сдача выдана полностью.");
            _balance = 0;
        }
    }

    // Вспомогательные методы

    private Dictionary<Coin, int> ParseCoinInput(string input)
    {
        Dictionary<Coin, int> coinCounts = new Dictionary<Coin, int>();
        foreach (Coin coin in Coins.Values)
        {
            coinCounts.Add(coin, 0);
        }

        string[] items = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (string item in items)
        {
            if (!ValidateCoinItemFormat(item, out int coinValue, out int quantity))
            {
                return null;
            }

            Coin coin = Coins[coinValue];
            coinCounts[coin] += quantity;
        }
        return coinCounts;
    }

    private bool ValidateCoinItemFormat(string item, out int coinValue, out int quantity)
    {
        coinValue = 0;
        quantity = 0;
        
        string[] parts = item.Split(':');
        if (parts.Length != 2)
        {
            Console.WriteLine("Неверный формат ввода. '" + item + "' не соответствует формату <номинал>:<количество>.");
            return false;
        }

        if (!int.TryParse(parts[0], out coinValue) || !int.TryParse(parts[1], out quantity))
        {
            Console.WriteLine("Неверный формат числа. '" + item + "' содержит недопустимые значения.");
            return false;
        }

        if (!ValidateCoinDenomination(coinValue))
        {
            Console.WriteLine("Неверный номинал монеты: " + coinValue + 
                             ". Допустимые: " + string.Join(", ", NominalCoins) + ".");
            return false;
        }

        if (quantity < 0)
        {
            Console.WriteLine("Количество монет не может быть отрицательным: " + quantity);
            return false;
        }

        return true;
    }

    private int CalculateTotal(Dictionary<Coin, int> coinCounts)
    {
        int total = 0;
        foreach (KeyValuePair<Coin, int> kvp in coinCounts)
        {
            total += kvp.Key.GetValue() * kvp.Value;
        }
        return total;
    }

    private void UpdateMachineCoins(Dictionary<Coin, int> coinCounts)
    {
        foreach (KeyValuePair<Coin, int> kvp in coinCounts)
        {
            _vendingMachineCoins[kvp.Key] += kvp.Value;
        }
    }

    private bool ValidateCoinDenomination(int denomination)
    {
        return NominalCoins.Contains(denomination);
    }

    private string GetUserInput(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine() ?? string.Empty;
    }

    private bool GetYesNoInput()
    {
        string input;
        while (true)
        {
            input = Console.ReadLine()?.Trim().ToLower() ?? string.Empty;
            if (input == "да")
            {
                return true;
            }
            else if (input == "нет")
            {
                return false;
            }
            else
            {
                Console.Write("Пожалуйста, введите 'да' или 'нет': ");
            }
        }
    }

    private int GetPositiveIntInput()
    {
        int value;
        while (true)
        {
            if (int.TryParse(Console.ReadLine(), out value) && value >= 0)
            {
                return value;
            }
            Console.Write("Пожалуйста, введите положительное число: ");
        }
    }

    private void DisplayCoins(Dictionary<Coin, int> coinDict)
    {
        Console.WriteLine("Собранные монеты:");
        foreach (int coinValue in NominalCoins)
        {
            Coin coin = Coins[coinValue];
            Console.WriteLine("- " + coinValue + " руб. - " + coinDict[coin] + " шт.");
        }
    }

    private Product GetProductByName(string name)
    {
        return _products.FirstOrDefault(p => 
            p.GetName().Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private Product GetProductById(int id)
    {
        if (id < 0 || id >= _products.Count)
        {
            return null;
        }
        return _products[id];
    }
}

public class Product
{
    private string _name;
    private int _price;
    private int _stock;

    public Product(string name, int price, int stock)
    {
        _name = name;
        _price = price;
        _stock = stock;
    }

    public string GetName() => _name;
    public int GetPrice() => _price;
    public int GetStock() => _stock;

    public void Restock(int quantity)
    {
        if (quantity > 0)
        {
            _stock += quantity;
        }
    }

    public void Sell(int quantity)
    {
        if (quantity > 0 && _stock >= quantity)
        {
            _stock -= quantity;
        }
    }
}

public class Coin
{
    private int _value;

    public Coin(int value)
    {
        _value = value;
    }

    public int GetValue() => _value;
}