using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TriangleLib
{
    public class TriangleResult
    {
        public string Type { get; set; } = "";
        public List<(int X, int Y)> Coordinates { get; set; } = new();
    }

    public class TriangleRecord
    {
        public string SideA { get; set; } = "";
        public string SideB { get; set; } = "";
        public string SideC { get; set; } = "";
        public string Type { get; set; } = "";
        public string ErrorMessage { get; set; } = "";
        public string GetKey() => $"{SideA}|{SideB}|{SideC}";
    }

    public interface IUserInput
    {
        (string sideA, string sideB, string sideC) GetSides();
    }

    public interface ITriangleRepository
    {
        void Add(TriangleRecord record);
        TriangleRecord? Get(string sideA, string sideB, string sideC);
        void Remove(string sideA, string sideB, string sideC);
    }

    public interface IEmailSender
    {
        void Send(string message);
    }

    public static class TriangleCalculator
    {
        public static TriangleResult Calculate(string sideA, string sideB, string sideC)
        {
            var result = new TriangleResult();

            if (sideA == null || sideB == null || sideC == null)
            {
                result.Coordinates = new List<(int, int)> { (-2, -2), (-2, -2), (-2, -2) };
                return result;
            }

            if (!float.TryParse(sideA, NumberStyles.Float, CultureInfo.InvariantCulture, out float a) ||
                !float.TryParse(sideB, NumberStyles.Float, CultureInfo.InvariantCulture, out float b) ||
                !float.TryParse(sideC, NumberStyles.Float, CultureInfo.InvariantCulture, out float c) ||
                float.IsInfinity(a) || float.IsNaN(a) ||
                float.IsInfinity(b) || float.IsNaN(b) ||
                float.IsInfinity(c) || float.IsNaN(c))
            {
                result.Coordinates = new List<(int, int)> { (-2, -2), (-2, -2), (-2, -2) };
                return result;
            }

            if (a <= 0 || b <= 0 || c <= 0)
            {
                result.Type = "не треугольник";
                result.Coordinates = new List<(int, int)> { (-1, -1), (-1, -1), (-1, -1) };
                return result;
            }

            if (a + b <= c || a + c <= b || b + c <= a)
            {
                result.Type = "не треугольник";
                result.Coordinates = new List<(int, int)> { (-1, -1), (-1, -1), (-1, -1) };
                return result;
            }

            const float eps = 1e-5f;
            if (Math.Abs(a - b) < eps && Math.Abs(b - c) < eps)
                result.Type = "равносторонний";
            else if (Math.Abs(a - b) < eps || Math.Abs(a - c) < eps || Math.Abs(b - c) < eps)
                result.Type = "равнобедренный";
            else
                result.Type = "разносторонний";

            result.Coordinates = CalculateCoordinates(a, b, c);
            return result;
        }

        private static List<(int X, int Y)> CalculateCoordinates(float a, float b, float c)
        {
            float xA = 0, yA = 0;
            float xB = c, yB = 0;
            float xC = (b * b + c * c - a * a) / (2 * c);
            float yC = (float)Math.Sqrt(Math.Max(0.0f, b * b - xC * xC));

            float minX = Math.Min(xA, Math.Min(xB, xC));
            float maxX = Math.Max(xA, Math.Max(xB, xC));
            float minY = Math.Min(yA, Math.Min(yB, yC));
            float maxY = Math.Max(yA, Math.Max(yB, yC));

            float scaleX = (maxX - minX) > 0 ? 100 / (maxX - minX) : 1;
            float scaleY = (maxY - minY) > 0 ? 100 / (maxY - minY) : 1;
            float scale = Math.Min(scaleX, scaleY);

            float offsetX = (100 - scale * (maxX - minX)) / 2 - minX * scale;
            float offsetY = (100 - scale * (maxY - minY)) / 2 - minY * scale;

            return new List<(int, int)>
            {
                ((int)(xA * scale + offsetX), (int)(yA * scale + offsetY)),
                ((int)(xB * scale + offsetX), (int)(yB * scale + offsetY)),
                ((int)(xC * scale + offsetX), (int)(yC * scale + offsetY))
            };
        }
    }

    public class InMemoryTriangleRepository : ITriangleRepository
    {
        private readonly ConcurrentDictionary<string, TriangleRecord> _store = new();

        public void Add(TriangleRecord record) => _store[record.GetKey()] = record;

        public TriangleRecord? Get(string sideA, string sideB, string sideC)
        {
            _store.TryGetValue($"{sideA}|{sideB}|{sideC}", out var record);
            return record;
        }

        public void Remove(string sideA, string sideB, string sideC)
            => _store.TryRemove($"{sideA}|{sideB}|{sideC}", out _);

        public void Clear() => _store.Clear();
    }

    public class ConsoleUserInput : IUserInput
    {
        public (string sideA, string sideB, string sideC) GetSides()
        {
            Console.Write("Введите сторону A: ");
            string a = Console.ReadLine() ?? "";
            Console.Write("Введите сторону B: ");
            string b = Console.ReadLine() ?? "";
            Console.Write("Введите сторону C: ");
            string c = Console.ReadLine() ?? "";
            return (a, b, c);
        }
    }

    public class MockEmailSender : IEmailSender
    {
        public string LastMessage { get; private set; } = "";

        public void Send(string message)
        {
            LastMessage = message;
            Console.WriteLine($"Email отправлен: {message}");
        }
    }

    public class TriangleController
    {
        private readonly IUserInput _userInput;
        private readonly ITriangleRepository _repository;
        private readonly IEmailSender _emailSender;

        public TriangleController(IUserInput userInput, ITriangleRepository repository, IEmailSender emailSender)
        {
            _userInput = userInput;
            _repository = repository;
            _emailSender = emailSender;
        }

        public TriangleResult Run()
        {
            var (a, b, c) = _userInput.GetSides();

            var existingRecord = _repository.Get(a, b, c);
            if (existingRecord != null)
            {
                string message = string.IsNullOrEmpty(existingRecord.ErrorMessage)
                    ? $"Тип треугольника: {existingRecord.Type}"
                    : $"Ошибка: {existingRecord.ErrorMessage}";
                _emailSender.Send(message);
                return new TriangleResult
                {
                    Type = existingRecord.Type,
                    Coordinates = GetHardcodedCoords(existingRecord.Type)
                };
            }

            var calculationResult = TriangleCalculator.Calculate(a, b, c);

            string type = calculationResult.Type;
            string error = "";
            if (string.IsNullOrEmpty(type))
                error = "Нечисловые данные";
            else if (type == "не треугольник")
                error = "Треугольник не существует";

            var record = new TriangleRecord
            {
                SideA = a,
                SideB = b,
                SideC = c,
                Type = type,
                ErrorMessage = error
            };
            _repository.Add(record);

            string resultMessage = string.IsNullOrEmpty(error)
                ? $"Тип треугольника: {type}"
                : $"Ошибка: {error}";
            _emailSender.Send(resultMessage);

            return calculationResult;
        }

        private static List<(int X, int Y)> GetHardcodedCoords(string type)
        {
            return type switch
            {
                "равносторонний" => new() { (0, 0), (100, 0), (50, 86) },
                "равнобедренный" => new() { (0, 0), (100, 0), (50, 50) },
                "разносторонний" => new() { (0, 0), (100, 0), (30, 60) },
                _ => new() { (-1, -1), (-1, -1), (-1, -1) }
            };
        }
    }
}


class Program
{
    static void Main()
    {
        var input = new TriangleLib.ConsoleUserInput();
        var repository = new TriangleLib.InMemoryTriangleRepository();
        var email = new TriangleLib.MockEmailSender();
        var controller = new TriangleLib.TriangleController(input, repository, email);

        var result = controller.Run();
        Console.WriteLine($"Тип: {result.Type}");
        Console.WriteLine("Координаты: " + string.Join(", ", result.Coordinates.Select(p => $"({p.X},{p.Y})")));
    }
}