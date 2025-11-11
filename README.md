# Estacionamento — Console App (.NET)

Sistema de **gestão de estacionamento** em console, pensado para o desafio da DIO (fork do repo `digitalinnovationone/trilha-net-fundamentos-desafio`).  
Implementa **inserção, remoção (com cobrança)**, **listagem**, **validação de placas do Brasil** (padrão antigo e Mercosul) e **persistência opcional** em JSON.

> Repositório base do desafio: https://github.com/digitalinnovationone/trilha-net-fundamentos-desafio

---

## 📌 Visão geral
- **Entrada/Saída**: console (menu simples).
- **Regras de preço**: `total = preço_inicial + (preço_por_hora * horas_arredondadas)`, onde `horas_arredondadas = ceil(minutos_totais/60)`.
- **Relógio**: horários salvos em **UTC** e exibidos no **fuso local**, evitando bugs de horário de verão.
- **Placas válidas**: `AAA0000` (antigo) **ou** `AAA0A00` (Mercosul). A entrada é normalizada (remove espaços, hífens e pontos) **antes** da validação.

---

## ⚙️ Funcionalidades
- **Adicionar veículo** (com validação e re‑prompt em caso de erro).
- **Remover veículo**:
  - Calcula a cobrança pelo período estacionado.
  - Exibe horário de entrada e saída.
  - Modo manual opcional para informar *X* horas e *Y* minutos.
- **Listar veículos** (ordenado por hora de entrada).
- **Consultar existência** por placa.

---

## 🧭 Regras de negócio
- **Tarifação**: preço inicial + (preço por hora × horas arredondadas para cima).
- **Validação de placa** (regex oficial, sem relaxar regra):
  - Antigo: `^[A-Z]{3}[0-9]{4}$` (ex.: `ABC1234`)
  - Mercosul: `^[A-Z]{3}[0-9][A-Z][0-9]{2}$` (ex.: `ABC1D23`)
- **Normalização**: `ABC-1234` → `ABC1234`, `abc.1d23` → `ABC1D23`.
- **Erros de validação**: o usuário é avisado e convidado a digitar novamente.

---

## 🏗️ Estrutura do projeto
```
.
├── Program.cs
├── Models
│   └── Vehicle.cs
└── Services
    └── Parking.cs
```

---

## 🚀 Como executar

### 1) Clonar seu fork e restaurar
```bash
git clone <seu-fork>
cd <pasta-do-projeto>
dotnet build
dotnet run
```


---

## 🧪 Exemplo de uso (sessão)

```
=== Estacionamento ===
Preço inicial (ex: 10,00): 50,00
Preço por hora (ex: 5,00): 4,00

1 - Adicionar veículo
2 - Remover veículo
3 - Listar veículos
4 - Consultar existência por placa
0 - Sair
Escolha: 1

Placa (AAA0000 ou AAA0A00): ABC-1234
Observações (opcional):
Veículo adicionado com sucesso.

Escolha: 3

Total: 1
----------------------------------------
Placa  : ABC1234
Entrada: 11/11/2025 10:05
Obs    : -
----------------------------------------

Escolha: 2
Placa: ABC1234
Informar horas/minutos manualmente? [s/N]: N
Entrada : 11/11/2025 10:05
Saída   : 11/11/2025 12:10
Horas (arredondadas): 2
Valor cobrado: R$ 58,00
```

> **Observação**: O valor foi `R$ 50,00` (inicial) + `2 × R$ 4,00` = `R$ 58,00`.

---

## 🔧 Configurações e comportamento

- **Moeda/Formatação**: `pt-BR` para saída de valores (`R$`) e datas.
- **Logs de erro**: mensagens claras em caso de validação de placa inválida.
- **Remoção/Consulta**: também validam o formato da placa, avisando o usuário.
- **Ordem da listagem**: por horário de entrada (mais antigos primeiro).

---

## 🛠️ Trechos relevantes (referência rápida)

### Normalização de placa
```csharp
public static string NormalizePlate(string plate)
{
    return new string(
        (plate ?? string.Empty)
            .Trim()
            .ToUpperInvariant()
            .Where(char.IsLetterOrDigit)
            .ToArray()
    );
}
```

### Validação (na `Parking`)
```csharp
private static readonly Regex _plateRegex = new(
    @"^(?:[A-Z]{3}[0-9]{4}|[A-Z]{3}[0-9][A-Z][0-9]{2})$",
    RegexOptions.Compiled | RegexOptions.IgnoreCase);

public bool IsValidPlate(string input, out string normalized)
{
    normalized = Vehicle.NormalizePlate(input);
    return _plateRegex.IsMatch(normalized);
}
```