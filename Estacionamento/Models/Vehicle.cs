using System;

namespace Estacionamento.Models
{
    public sealed class Vehicle
    {
        public string Plate { get; }
        public DateTime CheckInUtc { get; }
        public string? Notes { get; }

        public Vehicle(string plate, DateTime checkInUtc, string? notes = null)
        {
            if (string.IsNullOrWhiteSpace(plate))
                throw new ArgumentException("Placa inválida.", nameof(plate));

            Plate = NormalizePlate(plate);
            CheckInUtc = checkInUtc;
            Notes = notes;
        }

        public static string NormalizePlate(string plate)
        {
            return new string(
                plate.Trim()
                    .ToUpperInvariant()
                    .Where(char.IsLetterOrDigit)
                    .ToArray()
            );
        }
    }
}
