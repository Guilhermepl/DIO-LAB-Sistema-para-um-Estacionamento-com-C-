using System;
using System.Globalization;
using Estacionamento.Services;

CultureInfo.CurrentCulture = new CultureInfo("pt-BR");
Console.OutputEncoding = System.Text.Encoding.UTF8;

Console.WriteLine("=== Estacionamento ===");

decimal precoInicial = ReadDecimal("Preço inicial (ex: 10,00): ", 10.00m);
decimal precoHora    = ReadDecimal("Preço por hora (ex: 5,00): ", 5.00m);

var parking = new Parking(precoInicial, precoHora);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1 - Adicionar veículo");
    Console.WriteLine("2 - Remover veículo");
    Console.WriteLine("3 - Listar veículos");
    Console.WriteLine("4 - Consultar existência por placa");
    Console.WriteLine("0 - Sair");
    Console.Write("Escolha: ");

    var opt = Console.ReadLine();
    Console.WriteLine();

    try
    {
        switch (opt)
        {
            case "1":
                AddVehicleFlow(parking);
                break;

            case "2":
                RemoveVehicleFlow(parking);
                break;

            case "3":
                ListVehiclesFlow(parking);
                break;

            case "4":
                ExistsFlow(parking);
                break;

            case "0":
                Console.WriteLine("Encerrando...");
                return;

            default:
                Console.WriteLine("Opção inválida.");
                break;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Erro: {ex.Message}");
    }
}

static void AddVehicleFlow(Parking parking)
{
    string normalized;
    while (true)
    {
        Console.Write("Placa (AAA0000 ou AAA0A00): ");
        var plateInput = Console.ReadLine() ?? string.Empty;

        if (!parking.IsValidPlate(plateInput, out normalized))
        {
            Console.WriteLine(
                "Placa inválida. Formatos aceitos: AAA0000 (antigo) ou AAA0A00 (Mercosul).\n" +
                "Exemplos: ABC1234, ABC1D23.\nTente novamente.\n"
            );
            continue;
        }

        break;
    }

    Console.Write("Observações (opcional): ");
    var notes = Console.ReadLine();

    parking.AddVehicle(normalized, notes);
    Console.WriteLine("Veículo adicionado com sucesso.");
}


static void RemoveVehicleFlow(Parking parking)
{
    Console.Write("Placa: ");
    var plateInput = Console.ReadLine() ?? string.Empty;

    if (!parking.IsValidPlate(plateInput, out var normalized))
    {
        Console.WriteLine(
            "Placa inválida. Formatos aceitos: AAA0000 / AAA0A00. " +
            "Ex.: ABC1234, ABC1D23."
        );
        return;
    }

    Console.Write("Informar horas/minutos manualmente? [s/N]: ");
    var manual = (Console.ReadLine() ?? string.Empty).Trim()
        .Equals("s", StringComparison.OrdinalIgnoreCase);

    if (!manual)
    {
        var (charged, hours, inLocal, outLocal) = parking.RemoveVehicle(normalized);
        Console.WriteLine($"Entrada : {inLocal:dd/MM/yyyy HH:mm}");
        Console.WriteLine($"Saída   : {outLocal:dd/MM/yyyy HH:mm}");
        Console.WriteLine($"Horas (arredondadas): {hours}");
        Console.WriteLine($"Valor cobrado: {parking.FormatMoney(charged)}");
        return;
    }

    int horas = ReadInt("Horas: ", min: 0);
    int minutos = ReadInt("Minutos: ", min: 0, max: 59);

    var outUtc = DateTime.UtcNow;
    var inUtc = outUtc.AddHours(-horas).AddMinutes(-minutos);

    var (charged2, hours2, inLocal2, outLocal2) = parking.RemoveVehicle(normalized, checkoutUtc: outUtc);
    inLocal2 = TimeZoneInfo.ConvertTimeFromUtc(inUtc, TimeZoneInfo.Local);

    Console.WriteLine($"Entrada : {inLocal2:dd/MM/yyyy HH:mm} (ajustada manualmente)");
    Console.WriteLine($"Saída   : {outLocal2:dd/MM/yyyy HH:mm}");
    Console.WriteLine($"Horas (arredondadas): {hours2}");
    Console.WriteLine($"Valor cobrado: {parking.FormatMoney(charged2)}");
}

static void ListVehiclesFlow(Parking parking)
{
    var list = parking.ListVehicles();
    if (list.Count == 0)
    {
        Console.WriteLine("Nenhum veículo estacionado.");
        return;
    }

    Console.WriteLine($"Total: {list.Count}");
    Console.WriteLine("----------------------------------------");
    foreach (var item in list)
    {
        var notes = string.IsNullOrWhiteSpace(item.Notes) ? "-" : item.Notes;
        Console.WriteLine($"Placa  : {item.Plate}");
        Console.WriteLine($"Entrada: {item.CheckInLocal:dd/MM/yyyy HH:mm}");
        Console.WriteLine($"Obs    : {notes}");
        Console.WriteLine("----------------------------------------");
    }
}

static void ExistsFlow(Parking parking)
{
    Console.Write("Placa: ");
    var plateInput = Console.ReadLine() ?? string.Empty;

    if (!parking.IsValidPlate(plateInput, out var normalized))
    {
        Console.WriteLine(
            "Placa inválida. Formatos aceitos: AAA0000 / AAA0A00. " +
            "Ex.: ABC1234, ABC1D23."
        );
        return;
    }

    Console.WriteLine(parking.Exists(normalized) ? "Está estacionado." : "Não encontrado.");
}

static decimal ReadDecimal(string prompt, decimal @default)
{
    Console.Write(prompt);
    var input = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(input))
        return @default;

    input = input.Replace(',', '.');
    if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value >= 0)
        return value;

    Console.WriteLine("Valor inválido. Usando padrão.");
    return @default;
}

static int ReadInt(string prompt, int min = int.MinValue, int max = int.MaxValue)
{
    while (true)
    {
        Console.Write(prompt);
        var s = Console.ReadLine();
        if (int.TryParse(s, out var n) && n >= min && n <= max)
            return n;
        Console.WriteLine("Número inválido.");
    }
}
