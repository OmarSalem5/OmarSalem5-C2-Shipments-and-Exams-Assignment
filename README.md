
# OmarSalem5-C2-Shipments-and-Exams-Assignment
Assignment repo for assignment/1-21 ([C2] Shipments and Exams Assignment)

# Shipment Benchmarks (Task 19)

## BenchmarkDotNet Raw Output

<!-- Paste BenchmarkDotNet table here -->

## Rankings

### 10 lines

| Rank | Way | Time | Memory | Gen0 | Gen1 | Gen2 |
| :--- | :-- | :--- | :----- | :--- | :--- | :--- |
| 1    |     |      |        |      |      |      |
| 2    |     |      |        |      |      |      |
| 3    |     |      |        |      |      |      |

### 100 lines

| Rank | Way | Time | Memory | Gen0 | Gen1 | Gen2 |
| :--- | :-- | :--- | :----- | :--- | :--- | :--- |
| 1    |     |      |        |      |      |      |
| 2    |     |      |        |      |      |      |
| 3    |     |      |        |      |      |      |

### 1000 lines

| Rank | Way | Time | Memory | Gen0 | Gen1 | Gen2 |
| :--- | :-- | :--- | :----- | :--- | :--- | :--- |
| 1    |     |      |        |      |      |      |
| 2    |     |      |        |      |      |      |
| 3    |     |      |        |      |      |      |

### Winners

| Lines | Fastest | Least memory | Least GC |
| :---- | :------ | :----------- | :------- |
| 10    |         |              |          |
| 100   |         |              |          |
| 1000  |         |              |          |

## Answers

1. **Fastest at 1000 lines & speedup vs A:** <!-- Fill using your numbers -->
2. **Most memory & GC pressure (and why):** `StringConcat` لأن `string` غير قابل للتعديل (immutable)، فكل دمج ينسخ النص بالكامل.
3. **Difference between B and C (and why):** `BuilderWithCapacity` يحدد السعة مسبقاً لتقليل إعادة التخصيص (reallocations) ونسخ الـ buffer الداخلي.
4. **Choice for Task 09:** `BuilderWithCapacity` (أو `Builder` للأعداد الصغيرة).

