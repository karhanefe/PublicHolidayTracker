using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace PublicHolidayTrackerApp
{
    internal class Program
    {
        // 3 yılın tatillerini hafızada tutmak için cache
        private static readonly Dictionary<int, List<Holiday>> holidayCache = new Dictionary<int, List<Holiday>>();

        private static readonly int[] years = { 2023, 2024, 2025 };

        static void Main(string[] args)
        {
            // async metotları kullanmak için böyle çağırıyorum
            MainAsync().GetAwaiter().GetResult();
        }

        static async Task MainAsync()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8; // Türkçe karakter

            bool devam = true;

            while (devam)
            {
                Console.WriteLine("===== PublicHolidayTracker =====");
                Console.WriteLine("1. Tatil listesini göster (yıl seçmeli)");
                Console.WriteLine("2. Tarihe göre tatil ara (gg-aa formatı)");
                Console.WriteLine("3. İsme göre tatil ara");
                Console.WriteLine("4. Tüm tatilleri 3 yıl boyunca göster (2023–2025)");
                Console.WriteLine("5. Çıkış");
                Console.Write("Seçiminiz: ");

                string secim = Console.ReadLine();
                Console.WriteLine();

                switch (secim)
                {
                    case "1":
                        await Menu_TatilListesiGoster();
                        break;
                    case "2":
                        await Menu_TariheGoreAra();
                        break;
                    case "3":
                        await Menu_IsmeGoreAra();
                        break;
                    case "4":
                        await Menu_TumTatilleriGoster();
                        break;
                    case "5":
                        devam = false;
                        break;
                    default:
                        Console.WriteLine("Geçersiz seçim. 1-5 arası değer girin.\n");
                        break;
                }
            }

            Console.WriteLine("Programdan çıkılıyor...");
        }

        private static async Task Menu_TatilListesiGoster()
        {
            Console.Write("Yıl giriniz (2023, 2024, 2025): ");
            string yilStr = Console.ReadLine();

            if (!int.TryParse(yilStr, out int yil) || Array.IndexOf(years, yil) == -1)
            {
                Console.WriteLine("Geçersiz yıl.\n");
                return;
            }

            var holidays = await GetHolidaysForYear(yil);

            Console.WriteLine($"\n=== {yil} Resmi Tatilleri ===");
            foreach (var h in holidays)
            {
                Console.WriteLine($"{h.date} - {h.localName} ({h.name})");
            }
            Console.WriteLine();
        }

        private static async Task Menu_TariheGoreAra()
        {
            Console.Write("Tarih (gg-aa): ");
            string input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input) || input.Length != 5 || input[2] != '-')
            {
                Console.WriteLine("Format hatalı.\n");
                return;
            }

            string gunStr = input.Substring(0, 2);
            string ayStr = input.Substring(3, 2);

            if (!int.TryParse(gunStr, out int gun) || !int.TryParse(ayStr, out int ay))
            {
                Console.WriteLine("Tarih sayısal değil.\n");
                return;
            }

            Console.WriteLine($"\n=== {input} tarihine denk gelen tatiller ===");

            bool bulundu = false;

            foreach (var yil in years)
            {
                var holidays = await GetHolidaysForYear(yil);

                foreach (var h in holidays)
                {
                    if (DateTime.TryParse(h.date, out DateTime dt))
                    {
                        if (dt.Day == gun && dt.Month == ay)
                        {
                            Console.WriteLine($"{yil} - {h.date} - {h.localName} ({h.name})");
                            bulundu = true;
                        }
                    }
                }
            }

            if (!bulundu)
            {
                Console.WriteLine("Bu gün resmi tatil değil.");
            }

            Console.WriteLine();
        }

        private static async Task Menu_IsmeGoreAra()
        {
            Console.Write("İsim ara: ");
            string aranacak = Console.ReadLine()?.ToLower();

            if (string.IsNullOrWhiteSpace(aranacak))
            {
                Console.WriteLine("Boş arama olmaz.\n");
                return;
            }

            Console.WriteLine($"\n=== \"{aranacak}\" içeren tatiller ===");

            bool bulundu = false;

            foreach (var yil in years)
            {
                var holidays = await GetHolidaysForYear(yil);

                foreach (var h in holidays)
                {
                    string local = h.localName?.ToLower() ?? "";
                    string name = h.name?.ToLower() ?? "";

                    if (local.Contains(aranacak) || name.Contains(aranacak))
                    {
                        Console.WriteLine($"{yil} - {h.date} - {h.localName} ({h.name})");
                        bulundu = true;
                    }
                }
            }

            if (!bulundu)
            {
                Console.WriteLine("Uygun tatil bulunamadı.");
            }

            Console.WriteLine();
        }

        private static async Task Menu_TumTatilleriGoster()
        {
            Console.WriteLine("=== 2023-2025 Tüm Tatiller ===");

            foreach (var yil in years)
            {
                var holidays = await GetHolidaysForYear(yil);

                Console.WriteLine($"\n--- {yil} ---");
                foreach (var h in holidays)
                {
                    Console.WriteLine($"{h.date} - {h.localName} ({h.name})");
                }
            }

            Console.WriteLine();
        }

        private static async Task<List<Holiday>> GetHolidaysForYear(int year)
        {
            if (holidayCache.ContainsKey(year))
                return holidayCache[year];

            string url = $"https://date.nager.at/api/v3/PublicHolidays/{year}/TR";

            try
            {
                using (HttpClient client = new HttpClient())
                {
                    var response = await client.GetAsync(url);
                    string json = await response.Content.ReadAsStringAsync();

                    var options = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    };

                    var data = JsonSerializer.Deserialize<List<Holiday>>(json, options);
                    holidayCache[year] = data ?? new List<Holiday>();
                    return holidayCache[year];
                }
            }
            catch
            {
                return new List<Holiday>();
            }
        }
    }

    class Holiday
    {
        public string date { get; set; }
        public string localName { get; set; }
        public string name { get; set; }
        public string countryCode { get; set; }
        public bool @fixed { get; set; }
        public bool global { get; set; }
    }
}
