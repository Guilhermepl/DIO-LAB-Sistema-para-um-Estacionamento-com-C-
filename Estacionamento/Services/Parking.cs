using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Estacionamento.Models;

namespace Estacionamento.Services
{
    public sealed class Parking
    {
        private readonly decimal _initialPrice;
        private readonly decimal _pricePerHour;

        private readonly Dictionary<string, Vehicle> _parked = new(StringComparer.OrdinalIgnoreCase);

        private readonly string? _persistFile;
        private readonly CultureInfo _ptBr = new("pt-BR");

        private static readonly Regex _plateRegex = new(
            @"^(?:[A-Z]{3}[0-9]{4}|[A-Z]{3}[0-9][A-Z][0-9]{2})$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public Parking(decimal initialPrice, decimal pricePerHour, string? persistPath = null)
        {
            if (initialPrice < 0) throw new ArgumentOutOfRangeException(nameof(initialPrice));
            if (pricePerHour < 0) throw new ArgumentOutOfRangeException(nameof(pricePerHour));

            _initialPrice = initialPrice;
            _pricePerHour = pricePerHour;

            var persistEnv = Environment.GetEnvironmentVariable("PARKING_PERSIST");
            if (persistEnv == "1")
            {
                _persistFile = string.IsNullOrWhiteSpace(persistPath)
                    ? Path.Combine(AppContext.BaseDirectory, "parking_state.json")
                    : persistPath;
                Load();
            }
        }

        public bool IsValidPlate(string input, out string normalized)
        {
            normalized = Vehicle.NormalizePlate(input);
            return _plateRegex.IsMatch(normalized);
        }

        public void AddVehicle(string plate, string? notes = null, DateTime? checkInUtc = null)
        {
            var normalized = Vehicle.NormalizePlate(plate);

            if (!_plateRegex.IsMatch(normalized))
                throw new InvalidOperationException(
                    $"Placa inválida. Recebido: {normalized}. " +
                    "Formatos aceitos: AAA0000 (antigo) ou AAA0A00 (Mercosul). " +
                    "Ex.: ABC1234, ABC1D23."
                );

            if (_parked.ContainsKey(normalized))
                throw new InvalidOperationException("Já existe um veículo com essa placa estacionado.");

            var nowUtc = checkInUtc ?? DateTime.UtcNow;
            _parked[normalized] = new Vehicle(normalized, nowUtc, notes);

            Persist();
        }

        public (decimal charged, int hoursRounded, DateTime checkInLocal, DateTime checkOutLocal) RemoveVehicle(string plate, DateTime? checkoutUtc = null)
        {
            var normalized = Vehicle.NormalizePlate(plate);
            if (!_parked.TryGetValue(normalized, out var vehicle))
                throw new KeyNotFoundException("Veículo não encontrado.");

            var outUtc = checkoutUtc ?? DateTime.UtcNow;
            if (outUtc < vehicle.CheckInUtc)
                throw new InvalidOperationException("Horário de saída anterior ao de entrada.");

            var duration = outUtc - vehicle.CheckInUtc;
            var totalHours = Math.Ceiling(duration.TotalMinutes / 60.0);
            var hours = (int)totalHours;

            var charged = _initialPrice + (_pricePerHour * hours);

            _parked.Remove(normalized);
            Persist();

            return (
                charged: charged,
                hoursRounded: hours,
                checkInLocal: TimeZoneInfo.ConvertTimeFromUtc(vehicle.CheckInUtc, TimeZoneInfo.Local),
                checkOutLocal: TimeZoneInfo.ConvertTimeFromUtc(outUtc, TimeZoneInfo.Local)
            );
        }

        public IReadOnlyList<(string Plate, DateTime CheckInLocal, string? Notes)> ListVehicles()
        {
            return _parked.Values
                .OrderBy(v => v.CheckInUtc)
                .Select(v => (v.Plate, TimeZoneInfo.ConvertTimeFromUtc(v.CheckInUtc, TimeZoneInfo.Local), v.Notes))
                .ToList();
        }

        public bool Exists(string plate) => _parked.ContainsKey(Vehicle.NormalizePlate(plate));

        public string FormatMoney(decimal value) => value.ToString("C", _ptBr);

        private void Persist()
        {
            if (_persistFile is null) return;

            var data = _parked.Values.Select(v => new PersistModel
            {
                Plate = v.Plate,
                CheckInUtc = v.CheckInUtc,
                Notes = v.Notes
            }).ToList();

            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_persistFile, json);
        }

        private void Load()
        {
            if (_persistFile is null) return;
            if (!File.Exists(_persistFile)) return;

            var json = File.ReadAllText(_persistFile);
            var data = JsonSerializer.Deserialize<List<PersistModel>>(json) ?? new();

            _parked.Clear();
            foreach (var item in data)
            {
                _parked[item.Plate] = new Vehicle(item.Plate, item.CheckInUtc, item.Notes);
            }
        }

        private sealed class PersistModel
        {
            public string Plate { get; set; } = default!;
            public DateTime CheckInUtc { get; set; }
            public string? Notes { get; set; }
        }
    }
}
