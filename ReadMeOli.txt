# LegacyRenewalApp – Refaktoryzacja

## Opis zadania

Celem zadania była refaktoryzacja aplikacji `LegacyRenewalApp` bez zmiany jej funkcjonalności biznesowej.

Ograniczenia:
- nie modyfikowano `LegacyRenewalAppConsumer`
- nie modyfikowano `LegacyBillingGateway`
- zachowano publiczny kontrakt metody:
  `CreateRenewalInvoice(...)`

---

## Problem w kodzie początkowym

Klasa `SubscriptionRenewalService` zawierała jedną bardzo długą metodę, która:

- mieszała wiele odpowiedzialności:
  - walidację wejścia
  - pobieranie danych
  - logikę rabatów
  - opłaty dodatkowe
  - podatki
  - budowanie faktury
  - zapis i wysyłkę emaila

- miała:
  - dużą liczbę `if/else`
  - wysokie sprzężenie (coupling)
  - niską spójność (cohesion)
  - bezpośrednie użycie klasy statycznej (`LegacyBillingGateway`)
  - tworzenie zależności przez `new` wewnątrz serwisu

---

## Zakres refaktoryzacji

Refaktoryzacja została wykonana bez zmiany zachowania aplikacji (potwierdzone testami).

### 1. Wprowadzenie abstrakcji (DIP)

Dodano interfejsy:
- `ICustomerRepository`
- `ISubscriptionPlanRepository`
- `IBillingGateway`

Dodano adapter:
- `LegacyBillingGatewayAdapter`

Efekt:
- brak bezpośredniego użycia klasy statycznej
- niższy coupling

---

### 2. Wstrzykiwanie zależności (IoC)

Zmieniono konstruktor `SubscriptionRenewalService`:
- dodano konstruktor z zależnościami
- zachowano konstruktor bezparametrowy (dla kompatybilności)

---

### 3. Wydzielenie walidacji i normalizacji

Dodano:
- `RenewalRequest`
- `RenewalRequestValidator`
- `RenewalInputNormalizer`

Efekt:
- usunięcie walidacji z głównej metody
- lepsza separacja odpowiedzialności

---

### 4. Wydzielenie logiki rabatów

Dodano:
- `DiscountCalculator`
- `DiscountCalculationResult`

Efekt:
- usunięcie dużego bloku `if/else`
- lepsza czytelność i testowalność

---

### 5. Wydzielenie opłat dodatkowych

Dodano:
- `SupportFeeCalculator`
- `PaymentFeeCalculator`
- `TaxCalculator`

Efekt:
- dalsze rozbicie logiki biznesowej
- pojedyncze odpowiedzialności klas

---

## Zastosowane zasady

### SOLID

- **S (Single Responsibility)**  
  Każda klasa odpowiada za jeden obszar (np. rabaty, podatki)

- **O (Open/Closed)**  
  Możliwość dodania nowych kalkulatorów bez zmiany istniejących

- **D (Dependency Inversion)**  
  Serwis zależy od interfejsów, nie implementacji

---

### DRY
- usunięcie powtarzającej się logiki
- centralizacja kalkulacji

---

### Coupling & Cohesion

- zmniejszono coupling:
  - brak `new` w logice biznesowej
  - brak zależności od klasy statycznej

- zwiększono cohesion:
  - każda klasa ma jedną odpowiedzialność

---

## Testy

Dodano testy jednostkowe:
- pokrywające wszystkie główne scenariusze
- zapewniające brak zmiany logiki podczas refaktoryzacji

Uruchomienie:

```bash
dotnet test