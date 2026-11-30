using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    public enum LastGiftLanguage
    {
        Russian = 0,
        English = 1
    }

    /// <summary>
    /// Lightweight runtime localization for The Last Gift.
    /// Russian remains the default for fresh installs. UI Text components are
    /// refreshed centrally, including captions created by the existing runtime UI.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class LastGiftLocalization : MonoBehaviour
    {
        private const string LanguagePreferenceKey = "LastGift.Language";

        private static LastGiftLocalization instance;
        private static readonly Dictionary<string, string> RussianToEnglish = BuildTranslations();
        private static readonly Dictionary<string, string> EnglishToRussian = BuildReverseTranslations();

        private Text[] cachedLabels = new Text[0];
        private float nextCacheRefresh;

        public static LastGiftLanguage CurrentLanguage { get; private set; } = LastGiftLanguage.Russian;
        public static bool IsEnglish => CurrentLanguage == LastGiftLanguage.English;
        public static string CurrentLanguageLabel => IsEnglish ? "ENGLISH" : "РУССКИЙ";
        public static event Action LanguageChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null)
                return;

            GameObject localizationObject = new GameObject("The Last Gift Localization");
            instance = localizationObject.AddComponent<LastGiftLocalization>();
            DontDestroyOnLoad(localizationObject);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            int savedLanguage = PlayerPrefs.GetInt(LanguagePreferenceKey, (int)LastGiftLanguage.Russian);
            CurrentLanguage = savedLanguage == (int)LastGiftLanguage.English
                ? LastGiftLanguage.English
                : LastGiftLanguage.Russian;

            SceneManager.sceneLoaded += HandleSceneLoaded;
            RefreshLabelCache();
            RefreshCachedLabels();
        }

        private void OnDestroy()
        {
            if (instance != this)
                return;

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            instance = null;
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextCacheRefresh)
            {
                RefreshLabelCache();
                RefreshCachedLabels();
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RefreshLabelCache();
            RefreshCachedLabels();
        }

        public static void ToggleLanguage()
        {
            SetLanguage(IsEnglish ? LastGiftLanguage.Russian : LastGiftLanguage.English);
        }

        public static void SetLanguage(LastGiftLanguage language)
        {
            EnsureInstance();
            CurrentLanguage = language == LastGiftLanguage.English
                ? LastGiftLanguage.English
                : LastGiftLanguage.Russian;

            PlayerPrefs.SetInt(LanguagePreferenceKey, (int)CurrentLanguage);
            PlayerPrefs.Save();

            if (instance != null)
            {
                instance.RefreshLabelCache();
                instance.RefreshCachedLabels();
            }

            LanguageChanged?.Invoke();
        }

        /// <summary>Translates a source string in either direction.</summary>
        public static string Tr(string value)
        {
            if (string.IsNullOrEmpty(value))
                return value;

            // Keep the actual game brand unchanged in either language. The intro
            // card uses a separate, translatable caption ("THE FINAL GIFT").
            string titleCandidate = value.Trim().Trim('✦').Trim();
            if (string.Equals(titleCandidate, "THE LAST GIFT", StringComparison.Ordinal))
                return value;

            Dictionary<string, string> translations = IsEnglish
                ? RussianToEnglish
                : EnglishToRussian;

            string exact;
            if (translations.TryGetValue(value, out exact))
                return exact;

            // Many gameplay messages append a balance, timer, or reward number.
            // Translating known phrases inside the complete message keeps those
            // runtime values intact without changing the gameplay code that creates them.
            string result = value;
            foreach (KeyValuePair<string, string> pair in translations)
            {
                if (result.IndexOf(pair.Key, StringComparison.Ordinal) >= 0)
                    result = result.Replace(pair.Key, pair.Value);
            }

            // The timer suffix is a Cyrillic "С" in Russian and a Latin "S" in English.
            if (IsEnglish && result.StartsWith("TIME LEFT: ", StringComparison.Ordinal)
                && result.EndsWith(" С", StringComparison.Ordinal))
            {
                result = result.Substring(0, result.Length - 2) + " S";
            }
            else if (!IsEnglish && result.StartsWith("ОСТАЛОСЬ: ", StringComparison.Ordinal)
                && result.EndsWith(" S", StringComparison.Ordinal))
            {
                result = result.Substring(0, result.Length - 2) + " С";
            }

            return result;
        }

        private static void EnsureInstance()
        {
            if (instance == null)
                Bootstrap();
        }

        private void RefreshLabelCache()
        {
            Text[] found = Resources.FindObjectsOfTypeAll<Text>();
            List<Text> sceneLabels = new List<Text>(found.Length);

            for (int i = 0; i < found.Length; i++)
            {
                Text label = found[i];
                if (label == null || !label.gameObject.scene.IsValid())
                    continue;

                sceneLabels.Add(label);
            }

            cachedLabels = sceneLabels.ToArray();
            nextCacheRefresh = Time.unscaledTime + 0.25f;
        }

        private void RefreshCachedLabels()
        {
            for (int i = 0; i < cachedLabels.Length; i++)
            {
                Text label = cachedLabels[i];
                if (label == null)
                    continue;

                string localized = Tr(label.text);
                if (!string.Equals(label.text, localized, StringComparison.Ordinal))
                    label.text = localized;
            }
        }

        private static Dictionary<string, string> BuildReverseTranslations()
        {
            Dictionary<string, string> reverse = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> pair in RussianToEnglish)
            {
                if (!reverse.ContainsKey(pair.Value))
                    reverse.Add(pair.Value, pair.Key);
            }

            return reverse;
        }

        private static Dictionary<string, string> BuildTranslations()
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            string[] entries =
            {
                // Language control and common navigation.
                "ЯЗЫК", "LANGUAGE",
                "ENGLISH", "ENGLISH",
                "НАСТРОЙКИ", "SETTINGS",
                "НАЗАД В МЕНЮ", "BACK TO MENU",
                "НАЗАД", "BACK",
                "ВЫЙТИ", "QUIT",
                "НАЧАТЬ ИГРУ", "START GAME",
                "ПОНЯТНО, НАЧИНАЕМ!", "GOT IT, LET'S START!",
                "ПРОДОЛЖИТЬ", "CONTINUE",
                "ПРОДОЛЖИТЬ РАБОТУ", "CONTINUE WORKING",
                "ПРОБЕЛ — продолжить", "SPACE — CONTINUE",
                "ПРОБЕЛ — ДАЛЕЕ", "SPACE — NEXT",
                "ИГРАТЬ СНОВА", "PLAY AGAIN",
                "СЫГРАТЬ ЕЩЁ РАЗ", "PLAY AGAIN",
                "СЛЕДУЮЩИЙ ПОКУПАТЕЛЬ", "NEXT CUSTOMER",
                "УЛУЧШИТЬ ЛАВКУ", "UPGRADE SHOP",
                "НАЧАТЬ НОВЫЙ ДЕНЬ", "START NEW DAY",
                "ПЕРЕЙТИ К СБОРКЕ КОРОБКИ", "CONTINUE TO PACKING",
                "ПРОВЕРИТЬ ЗАКАЗ", "CHECK ORDER",
                "ОЧИСТИТЬ КОРОБКУ", "CLEAR BOX",
                "ЗАВЕРШИТЬ УПАКОВКУ", "FINISH WRAPPING",
                "ПРОПУСТИТЬ", "SKIP",
                "ВЫБРАТЬ ЗАКАЗ", "SELECT ORDER",
                "ВЕРНУТЬСЯ В ЛАВКУ", "RETURN TO SHOP",

                // Main menu, tutorial, and settings.
                "Добро пожаловать в «Последний подарок»", "Welcome to The Last Gift",
                "Добро пожаловать в маленькую рождественскую лавку!\nСобирай подарки по пожеланиям покупателей.\nЗа выполненные заказы получай монеты.\nВыбирай подарки и перетаскивай их в коробку мышью.",
                "Welcome to the little Christmas shop!\nPack gifts according to each customer's wishes.\nEarn coins for completed orders.\nChoose gifts and drag them into the box with your mouse.",
                "Обучение", "Tutorial",
                "Как играть", "HOW TO PLAY",
                "Понятно, начинаем!", "GOT IT, LET'S START!",
                "Общий размер шрифта игрового интерфейса. Увеличен для комфортного чтения.", "Overall game UI font size. Increased for comfortable reading.",
                "Минимальный масштаб текста перед учётом фактического разрешения экрана.", "Minimum text scale before the actual screen resolution is applied.",
                "Необязательно: собственный шрифт. Если поле пустое, используется встроенный шрифт Unity.", "Optional custom font. Leave empty to use Unity's built-in font.",
                "ОБЩАЯ ГРОМКОСТЬ", "MASTER VOLUME",
                "МУЗЫКА", "MUSIC",
                "ЗВУКОВЫЕ ЭФФЕКТЫ", "SOUND EFFECTS",
                "ПОЛНОЭКРАННЫЙ РЕЖИМ", "FULLSCREEN",
                "РАЗРЕШЕНИЕ ЭКРАНА", "SCREEN RESOLUTION",

                "1. ЗАКАЗ:", "1. ORDER:",
                "слева читай пожелание и список подарков. Перетаскивай нужные предметы с полки справа в коробку по центру.", "read the customer's wish and gift list on the left. Drag the required items from the shelf on the right into the box in the center.",
                "2. ОЧЕРЕДЬ:", "2. QUEUE:",
                "после заказа выбери следующего покупателя. В очереди бывает до трёх заказов. У срочного заказа есть таймер бонуса: если время выйдет, пропадёт только бонус, а не сам заказ.", "after completing an order, choose the next customer. Up to three orders can wait in the queue. Urgent orders have a bonus timer: when it expires, only the bonus is lost, not the order.",
                "3. ТАЙНОЕ ЖЕЛАНИЕ:", "3. SECRET WISH:",
                "иногда нужно угадать подходящий подарок по подсказке покупателя. Верный ответ приносит монеты; ошибка не мешает выполнить заказ.", "sometimes you must guess the right gift from the customer's clue. A correct answer earns coins; a wrong answer does not block the order.",
                "4. ГОЛОВОЛОМКА 4×4:", "4. 4×4 PUZZLE:",
                "открой её отдельной кнопкой, размести детали в клетках и поворачивай правой кнопкой мыши, клавишей R или пробелом. После решения появится короткая проверка качества.", "open it with its own button, place the pieces in the cells, and rotate them with the right mouse button, R, or Space. A short quality check follows when you solve it.",
                "5. ОФОРМЛЕНИЕ:", "5. WRAPPING:",
                "когда коробка готова, нажми «ПРОВЕРИТЬ ЗАКАЗ», затем выбери бумагу, ленту и открытку. Совпадение с 2 из 3 предпочтений покупателя даёт бонус, все 3 — репутацию. Некоторые события могут временно требовать все три совпадения.", "when the box is ready, press CHECK ORDER, then choose paper, ribbon, and a card. Matching 2 of the customer's 3 preferences earns a bonus; matching all 3 earns reputation. Some events temporarily require all three matches.",
                "6. ПРОВЕРКА КАЧЕСТВА:", "6. QUALITY CHECK:",
                "поправь ленту, прикрепи открытку или заклей отмеченное место. Есть таймер и кнопка «ПРОПУСТИТЬ»; основная награда за заказ сохранится.", "straighten the ribbon, attach the card, or seal the marked spot. There is a timer and a SKIP button; the main order reward is preserved.",
                "7. СОБЫТИЯ И УЛУЧШЕНИЯ:", "7. EVENTS AND UPGRADES:",
                "между заказами иногда появляются сюрпризы и задания — например, нужно рассортировать перепутанные подарки. Читай условия на карточке. Монеты можно тратить на улучшения мастерской.", "surprises and challenges sometimes appear between orders—for example, sorting mixed-up gifts. Read the instructions on each card. Spend coins on workshop upgrades.",
                "8. ПАУЗА И НАСТРОЙКИ:", "8. PAUSE AND SETTINGS:",
                "нажми ESC во время игры. В меню паузы можно продолжить, вернуться в меню или настроить общую громкость, музыку, эффекты и параметры экрана.", "press ESC during the game. From the pause menu you can resume, return to the main menu, or adjust master volume, music, sound effects, and display settings.",

                // Queue and customer/order screen.
                "Очередь покупателей", "Customer Queue",
                "ПОКУПАТЕЛИ ОЖИДАЮТ", "CUSTOMERS WAITING",
                "В мастерской ждут рождественские заказы", "Christmas orders are waiting in the workshop",
                "Выбери, какой заказ выполнять следующим.\nОстальные останутся в очереди.", "Choose which order to complete next.\nThe others will stay in the queue.",
                "Сейчас покупателей нет. Новые заказы появятся здесь.", "No customers are waiting right now. New orders will appear here.",
                "ЗАКАЗ НЕ ПРОПАДЁТ, ДАЖЕ ЕСЛИ БОНУС ЗА СРОЧНОСТЬ УЖЕ НЕДОСТУПЕН.", "THE ORDER WILL NOT DISAPPEAR WHEN ITS URGENCY BONUS EXPIRES.",
                "ОБЫЧНЫЙ ЗАКАЗ", "REGULAR ORDER",
                "БОНУС ЗА СРОЧНОСТЬ УЖЕ НЕДОСТУПЕН", "URGENCY BONUS EXPIRED",
                "ОЖИДАНИЕ ", "WAITING ",
                "СРОЧНО • +", "URGENT • +",
                "СРОЧНО • БОНУС УТРАЧЕН", "URGENT • BONUS LOST",
                "Не удалось загрузить заказ. Вернись в меню и начни игру заново.", "Could not load the order. Return to the menu and start a new game.",
                "Сейчас нет активного заказа.", "There is no active order right now.",
                "Заказ не выполнен. Проверь подарки и попробуй ещё раз.", "Order not completed. Check the gifts and try again.",
                "ВАШ ПОКУПАТЕЛЬ", "YOUR CUSTOMER",
                "Пожелание покупателя", "CUSTOMER'S WISH",
                "В ЗАКАЗЕ НУЖНО", "GIFTS REQUIRED",
                "КОРОБКА ДЛЯ УПАКОВКИ — ", "GIFT BOX — ",
                "Перетаскивай сюда подарки с полки справа", "Drag gifts here from the shelf on the right",
                "ПЕРЕТАЩИ СЮДА ПОДАРОК", "DROP A GIFT HERE",
                "ПОДАРКИ НА ПОЛКЕ", "GIFTS ON THE SHELF",
                "ПОДАРКИ И НОВАЯ ПОЛКА ✦", "GIFTS AND NEW SHELF ✦",
                "Зажми предмет и перетащи его", "Click and drag an item",
                "Перетащи подарки с правой полки в коробку по центру.", "Drag gifts from the shelf on the right into the box in the center.",
                "Сначала перетащи подарки с полки в коробку.", "Drag the gifts from the shelf into the box first.",
                "Коробка очищена. Можно собрать заказ заново.", "The box is empty. You can pack the order again.",
                "Отпусти подарок над коробкой, чтобы положить его внутрь.", "Release a gift over the box to place it inside.",
                "Коробка заполнена. Очисти её или проверь заказ.", "The box is full. Clear it or check the order.",
                "Подарок «", "Gift “",
                "» помещён в коробку. Можно добавить ещё.", "” placed in the box. You can add another.",
                "Заказ пока собран неверно. ", "The order is not packed correctly yet. ",
                "Не хватает: ", "Missing: ",
                "Лишние подарки: ", "Extra gifts: ",
                "БАЛАНС: ", "BALANCE: ",
                "МОНЕТ ✦", "COINS ✦",
                "монет", "coins",
                "монету", "coin",
                "Неверно", "Incorrect",

                // Secret wishes and rewards.
                "ТАЙНОЕ ЖЕЛАНИЕ ПОКУПАТЕЛЯ", "CUSTOMER'S SECRET WISH",
                "Какой подарок подойдёт этому человеку?", "Which gift would this person like?",
                "За правильный ответ: +", "Correct answer: +",
                "Верно! Покупатель будет очень рад такому подарку.", "Correct! The customer will be delighted with this gift.",
                "Похоже, этот подарок не совсем подходит. Ничего страшного — заказ остаётся в силе, и ты всё равно можешь собрать коробку.", "It looks like this gift is not quite right. That's okay—the order is still active, and you can continue packing the box.",
                "Отличный выбор!", "Great choice!",
                "Попробуем другой подарок в следующий раз", "Let's try a different gift next time",
                "Угаданное желание", "Secret wish guessed",
                "Ответ на тайное желание", "Secret wish answer",
                "Экран оформления недоступен. Заказ будет завершён без блокировки.", "Wrapping screen is unavailable. The order will be completed without blocking progress.",
                "БОНУС ЗА ЭТО ПРОИСШЕСТВИЕ УЖЕ ПОЛУЧЕН", "BONUS FOR THIS EVENT ALREADY CLAIMED",

                // Gift wrapping.
                "Экран оформления подарка", "Gift Wrapping",
                "УКРАШЕНИЕ ПОДАРКА", "GIFT DECORATION",
                "Покупатель не указал предпочтения по оформлению. Выбери подходящий вариант самостоятельно.", "The customer has no wrapping preferences. Choose the style you like.",
                "Карточка пожелания покупателя", "Customer's wrapping preferences",
                "УПАКОВОЧНАЯ БУМАГА", "WRAPPING PAPER",
                "КРАСНАЯ", "RED",
                "ЗЕЛЁНАЯ", "GREEN",
                "СИНЯЯ", "BLUE",
                "ЗОЛОТАЯ", "GOLD",
                "РОЗОВАЯ", "PINK",
                "ЛЕНТА И СТИЛЬ", "RIBBON AND STYLE",
                "БОЛЬШАЯ\nКРАСНАЯ", "LARGE\nRED",
                "БОЛЬШАЯ\nЗОЛОТАЯ", "LARGE\nGOLD",
                "ЗЕЛЁНАЯ\nКЛАССИЧЕСКАЯ", "CLASSIC\nGREEN",
                "ТОНКАЯ\nСИНЯЯ", "THIN\nBLUE",
                "НЕЖНО-\nРОЗОВАЯ", "SOFT\nPINK",
                "ПРАЗДНИЧНАЯ ОТКРЫТКА", "CHRISTMAS CARD",
                "РОЖДЕСТВО", "CHRISTMAS",
                "ТЁПЛЫХ ПРАЗДНИКОВ", "SEASON'S GREETINGS",
                "С ЛЮБОВЬЮ", "WITH LOVE",
                "МЕЧТЫ", "DREAMS",
                "СЧАСТЬЯ", "HAPPINESS",
                "ТВОЙ ПОДАРОК", "YOUR GIFT",
                "нежно-розовая", "soft pink",
                "красная", "red",
                "зелёная", "green",
                "синяя", "blue",
                "золотая", "gold",
                "большая красная", "large red",
                "большая золотая", "large gold",
                "классическая зелёная", "classic green",
                "тонкая синяя", "thin blue",
                "Тёплых и уютных праздников!", "Warm and cozy holiday wishes!",
                "Пусть мечты сбываются!", "May your dreams come true!",
                "С теплом и любовью!", "With warmth and love!",
                "Радости и чудес!", "Joy and wonder!",
                "Счастливого Рождества!", "Merry Christmas!",
                "Нужны {0} бумага, {1} лента и открытка «{2}».", "I need {0} wrapping paper, a {1} ribbon, and the card \"{2}\"",
                "МАЛЕНЬКАЯ", "SMALL",

                // Shop upgrades.
                "Улучшения мастерской", "Workshop Upgrades",
                "МАСТЕРСКАЯ", "WORKSHOP",
                "РОЖДЕСТВЕНСКАЯ ГИРЛЯНДА", "CHRISTMAS GARLAND",
                "Добавит тёплые огоньки в заголовок лавки.", "Adds warm lights to the shop sign.",
                "ДОПОЛНИТЕЛЬНАЯ ПОЛКА", "EXTRA SHELF",
                "Небольшое украшение и новая полка в мастерской.", "A small decoration and a new shelf in the workshop.",
                "ПРЕМИАЛЬНАЯ УПАКОВКА", "PREMIUM WRAPPING",
                "Золотая бумага и лента станут выбором по умолчанию.", "Gold paper and ribbon become the default choice.",
                "Улучшения сохраняются до конца этого прохождения.", "Upgrades are kept until this playthrough ends.",
                "НАЗАД К ЗАКАЗУ", "BACK TO ORDER",
                "КУПИТЬ · ", "BUY · ",
                "Недостаточно монет или улучшение уже куплено.", "Not enough coins, or this upgrade has already been purchased.",

                // Random Christmas events.
                "Рождественское событие", "Christmas Event",
                "РОЖДЕСТВЕНСКОЕ ПРОИСШЕСТВИЕ ✦", "CHRISTMAS INCIDENT ✦",
                "Эльфы перепутали подарки! Перетащи каждый подарок в правильное место.", "The elves mixed up the gifts! Drag each gift to the correct place.",
                "Перетащи подарки в нужные места. Ошибка не страшна — попробуй ещё раз!", "Drag the gifts to the correct places. Mistakes are okay—try again!",
                "ОСТАЛОСЬ: 30 С", "TIME LEFT: 30 S",
                "ОСТАЛОСЬ: ", "TIME LEFT: ",
                "Отпусти подарок над одним из четырёх мест сортировки.", "Release a gift over one of the four sorting spots.",
                "Не подходит. Попробуй другое место.", "Not quite. Try another spot.",
                "Все подарки на местах! Сейчас проверим работу эльфов…", "All gifts are in place! Let's check the elves' work…",
                "Верно! Осталось подарков: ", "Correct! Gifts remaining: ",
                "МОЖНО ПРОДОЛЖАТЬ — НЕ СПЕШИ!", "YOU CAN CONTINUE — TAKE YOUR TIME!",
                "Время вышло, но прогресс сохранён. Закончи сортировку в своём темпе.", "Time is up, but your progress is saved. Finish sorting at your own pace.",
                "✦ УРА! ВСЕ ПОДАРКИ РАССОРТИРОВАНЫ! ✦", "✦ HOORAY! ALL GIFTS ARE SORTED! ✦",
                "Эльфам снова можно доверять!", "The elves can be trusted again!",
                "Все подарки вернулись на свои места. Лавка снова готова принимать покупателей!", "All gifts are back where they belong. The shop is ready to welcome customers again!",
                "ПРОДОЛЖИТЬ РАБОТУ", "KEEP WORKING",
                "БОНУС В КАССУ: +", "CASH BONUS: +",
                "БОНУС: +5 монет к следующему успешно выполненному заказу.", "BONUS: +5 coins for the next successfully completed order.",
                "ПОДАРОК ВОЗВРАЩЁН", "GIFT RETURNED",

                "ПРАЗДНИЧНЫЙ УСПЕХ", "FESTIVE SUCCESS",
                "ПОЗДРАВЛЯЕМ!", "CONGRATULATIONS!",
                "Пустая очередь", "Queue is empty",
                "ЗИМНЕЕ ЧУДО", "WINTER WONDER",
                "ГОЛОВОЛОМКА 4×4", "4×4 PUZZLE",
                "Тайное желание покупателя", "Customer's secret wish",
                "СРОЧНО • БОНУС +", "URGENT • BONUS +",
                "НОВАЯ ПОЛКА ✦", "NEW SHELF ✦",
                "Последний подарок", "The Last Gift",
                "Не удалось открыть головоломку: ", "Unable to open the puzzle: ",
                "Сцена головоломки не найдена в Build Settings: ", "Puzzle scene was not found in Build Settings: ",
                "Сцена головоломки не загрузилась: ", "Puzzle scene could not be loaded: ",
                "Не удалось загрузить картинку подарка.", "Could not load the gift image.",
                " бумага, ", " paper, ",
                " лента и открытка «", " ribbon and card “",
                "ВЫЙТИ В МЕНЮ", "RETURN TO MENU",
                "ВЫЙТИ В МЕНЮ?", "RETURN TO MENU?",
                "Текущая попытка будет завершена. Ты сможешь начать новую игру из главного меню.", "The current run will end. You can start a new game from the main menu.",
                "Зимнее чудо", "Winter wonder",

                "Настройки", "Settings",
                "Главное меню", "Main Menu",
                "ПАУЗА", "PAUSE",
                "ОСТАТЬСЯ", "STAY",
                "Перепутанные подарки", "Mixed-up gifts",
                "Происшествие завершено", "Incident Complete",
                "Итоги рождественской кампании", "Christmas Campaign Results",

                "ДЕНЬ ", "DAY ",
                "РЕП. ", "REP. ",
                "ЗАКАЗ №", "ORDER #",
                "БОНУС +", "BONUS +",
                " • ЕЩЁ ", " • TIME LEFT ",
                "БОНУС УЖЕ УТРАЧЕН", "BONUS EXPIRED",
                "ГОТОВО!", "DONE!",
                "ТАЙМЕР", "TIMER",
                "ВЫБЕРИ ЯЗЫК", "CHOOSE LANGUAGE",
                "Проверка качества подарка", "Gift Quality Check",
                "Миша? Ты принёс мне подарок?", "Misha? Did you bring me a gift?",
                "Какой красивый шарф! Я сейчас его надену...", "What a beautiful scarf! I'll put it on now...",

                // Customer feedback, rewards, and daily summary.
                "Заказ выполнен", "Order Completed",
                "Заказ выполнен!", "ORDER COMPLETED!",
                "Невероятно! Каждая деталь на своём месте!", "Incredible! Every detail is in the right place!",
                "Идеально! Столько заботы в каждой мелочи!", "Perfect! So much care in every little detail!",
                "Ты настоящий мастер упаковки!", "You're a true gift-wrapping expert!",
                "Вот это мастерство! Всё получилось идеально!", "What craftsmanship! Everything is perfect!",
                "Каждая деталь на своём месте. Невероятно!", "Every detail is in the right place. Amazing!",
                "Спасибо, но я просила немного другое оформление.", "Thank you, but I had a slightly different style in mind.",
                "Жаль, что не все мои пожелания по упаковке учтены.", "I'm sorry not all my wrapping preferences were followed.",
                "Подарок собран, но упаковка не совсем такая, как я представляла.", "The gift is ready, but the wrapping is not quite what I imagined.",
                "Спасибо, но я просил немного другое оформление.", "Thank you, but I had a slightly different style in mind.",
                "Подарок собран, но упаковка не совсем такая, как я представлял.", "The gift is ready, but the wrapping is not quite what I imagined.",
                "Спасибо. Подарок получился неплохим.", "Thank you. The gift turned out quite nice.",
                "Благодарю. В следующий раз можно постараться ещё аккуратнее.", "Thank you. We can make it even neater next time.",
                "Спасибо за работу. Есть несколько деталей, которые можно улучшить.", "Thank you for your work. A few details could be improved.",
                "Как красиво! Именно такой подарок я и хотела!", "How beautiful! This is exactly the gift I wanted!",
                "Спасибо! Я уверена, близкому человеку очень понравится!", "Thank you! I'm sure my loved one will adore it!",
                "Как красиво! Именно такой подарок я и хотел!", "How beautiful! This is exactly the gift I wanted!",
                "Спасибо! Я уверен, близкому человеку очень понравится!", "Thank you! I'm sure my loved one will adore it!",
                "Спасибо! Получилось очень аккуратно.", "Thank you! It looks so neat.",
                "Получилось просто замечательно!", "It turned out wonderful!",
                "Спасибо, я очень довольна подарком!", "Thank you, I'm very happy with the gift!",
                "Спасибо, я очень доволен подарком!", "Thank you, I'm very happy with the gift!",
                "Особенный подарок готов.", "A special gift is ready.",
                "Оформление не совпало с пожеланиями покупателя. В следующий раз стоит внимательнее выбрать бумагу, ленту и открытку.", "The wrapping did not match the customer's wishes. Next time, choose the paper, ribbon, and card more carefully.",
                "Заказ выполнен. Покупатель принимает подарок, но некоторые детали упаковки можно улучшить.", "The order is complete. The customer accepts the gift, but some wrapping details could be improved.",
                "Покупателю очень понравилось оформление подарка!", "The customer loved the gift wrapping!",
                "Покупатель в восторге! Все пожелания выполнены, а упаковка безупречна.", "The customer is delighted! Every wish was fulfilled, and the wrapping is flawless.",
                "Подарок передан покупателю.", "The gift has been handed to the customer.",
                "Бонус за удачное оформление: +", "Wrapping bonus: +",
                "Бонус за срочность: +", "Urgency bonus: +",
                "Идеальное сочетание! Репутация +", "Perfect match! Reputation +",
                "Конец дня", "End of Day",
                "Рабочий день окончен!", "The workday is over!",
                "Выполнено заказов: ", "Orders completed: ",
                "Заработано монет: ", "Coins earned: ",
                "Отличная работа! Завтра лавка снова откроется.", "Great work! The shop will open again tomorrow.",

                // Story campaign dialogue.
                "Хозяин лавки", "Shopkeeper",
                "Миша", "Misha",
                "Мама", "Mother",
                "Рассказчик", "Narrator",
                "Вечер 24 декабря. Спасибо, что помогаешь мне успеть до закрытия!", "It's the evening of December 24. Thank you for helping me finish before closing!",
                "Здравствуйте. Моя мама — медсестра. Сегодня она снова будет на ночной смене.", "Hello. My mother is a nurse. She's working the night shift again today.",
                "Когда на улице холодно, мама всегда отдаёт мне свой шарф. Я хочу подарить ей новый.", "When it's cold outside, Mom always gives me her scarf. I want to give her a new one.",
                "Поможем покупателям, а потом вместе подумаем, как исполнить твоё желание.", "Let's help the customers, then we'll find a way to make your wish come true.",
                "Первый заказ готов. Отличная работа — монеты уже в кассе!", "The first order is ready. Great work—the coins are already in the till!",
                "Я тоже помогал с поручениями и немного накопил. Но до шарфа пока не хватает.", "I've helped with some errands and saved a little too. But I still don't have enough for the scarf.",
                "Не переживай. У нас ещё есть время до закрытия.", "Don't worry. We still have time before closing.",
                "Я снова здесь. Я накопил немного, но красивый шарф всё ещё мне не по карману.", "I'm back. I've saved a little, but I still can't afford a lovely scarf.",
                "Сегодня особенный вечер. Для тебя будет рождественская скидка.", "Tonight is a special evening. I'll give you a Christmas discount.",
                "Это наш последний заказ. Давай красиво упакуем шарф для твоей мамы.", "This is our final order. Let's wrap the scarf beautifully for your mother.",
                "Спасибо! Теперь я успею встретить маму после смены с подарком.", "Thank you! Now I can meet Mom after her shift with a gift.",
                "Иногда самый дорогой подарок — не тот, который стоит больше всего. А тот, в который вложили любовь.", "Sometimes the most precious gift is not the one that costs the most, but the one filled with love.",

                // Intro cinematic.
                "24 декабря. В городе тихо падает снег.", "December 24. Snow is falling softly over the town.",
                "В маленькой рождественской лавке хозяин готовится закрыться.", "In a small Christmas shop, the shopkeeper is getting ready to close.",
                "К двери подходит мальчик. Он пришёл не просто за подарком.", "A boy approaches the door. He's here for more than just a gift.",
                "Его мама — медсестра. Этой ночью она снова будет на смене.", "His mother is a nurse. Tonight, she'll be working another shift.",
                "Мальчик мечтает подарить ей тёплый шарф — такой, каким мама укрывает его.", "The boy dreams of giving her a warm scarf—the kind she wraps around him.",
                "Но ему не хватает денег. Хозяин решает помочь.", "But he doesn't have enough money. The shopkeeper decides to help.",
                "24 ДЕКАБРЯ  ·  РОЖДЕСТВЕНСКИЙ ВЕЧЕР", "DECEMBER 24  ·  CHRISTMAS EVE",
                "ПОСЛЕДНИЙ ПОДАРОК", "THE FINAL GIFT",
                "ОДНА ПРОСТАЯ ПРОСЬБА МОЖЕТ ИЗМЕНИТЬ ЭТОТ ВЕЧЕР.", "ONE SIMPLE REQUEST CAN CHANGE THIS EVENING.",
                "ПРОБЕЛ — ДАЛЕЕ", "SPACE — NEXT",

                // Good ending.
                "Вечер 24 декабря. Спасибо, что помогаешь мне успеть до закрытия!", "It's the evening of December 24. Thank you for helping me finish before closing!",
                "Вечер 24 декабря. Спасибо за твою заботу и хорошую работу: покупатели довольны, а лавка пережила праздничный день.", "It's the evening of December 24. Thank you for your care and hard work: the customers are happy, and the shop made it through the holiday.",
                "Этот шарф для мамы Миши теперь готов. Пора помочь ему успеть к концу её ночной смены.", "Misha's mother's scarf is ready. Let's help him reach her before her night shift ends.",
                "Хозяин лавки бережно протягивает мальчику красиво упакованный шарф для мамы.", "The shopkeeper gently hands the boy a beautifully wrapped scarf for his mother.",
                "«Спасибо! Мама будет очень рада», — тихо говорит мальчик.", "“Thank you! Mom will be so happy,” the boy says softly.",
                "С подарком в руках он выходит в рождественскую ночь.", "Holding the gift, he steps out into the Christmas night.",
                "Он спешит встретить маму-медсестру после её ночной рождественской смены.", "He hurries to meet his mother, a nurse, after her Christmas night shift.",
                "У фонаря его ждёт мама, которая только что закончила рождественскую смену.", "His mother, who has just finished her Christmas shift, is waiting by the streetlight.",
                "Как же он мне идёт. Спасибо, мой родной!", "It fits me so well. Thank you, my dear!",
                "Мама крепко обнимает Мишу. Хозяин лавки смотрит на них издалека и улыбается.", "His mother hugs Misha tightly. The shopkeeper watches them from afar and smiles.",
                "«Иногда самый дорогой подарок — не тот, который стоит больше всего.\nА тот, в который вложили любовь».", "“Sometimes the most precious gift is not the one that costs the most,\nbut the one filled with love.”",
                "ИТОГИ РОЖДЕСТВЕНСКОЙ СМЕНЫ", "CHRISTMAS SHIFT SUMMARY",
                "Покупателей обслужено: ", "Customers served: ",
                "Довольны покупатели: ", "Happy customers: ",
                "Показатели кампании", "Campaign Stats",
                "Каждый заказ и каждая улыбка имели значение", "Every order and every smile mattered",
                "ПОСЛЕДНЕЕ РОЖДЕСТВО", "THE LAST CHRISTMAS",
                "ПЛОХАЯ КОНЦОВКА", "BAD ENDING",

                // Bad ending.
                "Ошибки в заказах и недовольство покупателей лишили лавку доверия и выручки. Хозяин больше не может продолжать работу.", "Order mistakes and unhappy customers cost the shop its trust and income. The shopkeeper can no longer keep the business open.",
                "Итоги смены:\n", "Shift summary:\n",
                "Заказы выполнены: ", "Orders completed: ",
                "Покупатели довольны: ", "Happy customers: ",
                "Неудачных попыток упаковки: ", "Failed packing attempts: ",
                "Плохо выполненных заказов: ", "Poorly completed orders: ",
                "Репутация лавки: ", "Shop reputation: ",
                "Вечер 24 декабря. Лавка почти опустела. На витрине лежит незаконченный шарф, который хозяин обещал Мише к Рождеству.", "It's the evening of December 24. The shop is almost empty. An unfinished scarf lies in the window—the one the shopkeeper promised Misha for Christmas.",
                "Ошибки в упаковке и незаконченные заказы подорвали доверие к лавке. Теперь касса почти пуста.", "Packing mistakes and unfinished orders have shaken the shop's reputation. Now the till is almost empty.",
                "Здравствуйте. Вы обещали, что шарф для мамы будет готов сегодня. Она скоро заканчивает смену. Можно его забрать?", "Hello. You promised my mother's scarf would be ready today. Her shift is almost over. Can I take it?",
                "Миша, прости. Из-за ошибок с заказами и возвратов лавка потеряла выручку. Я не успел закончить твой шарф.", "Misha, I'm sorry. Order mistakes and refunds cost the shop its income. I couldn't finish your scarf.",
                "На витрине остался только недовязанный шарф и клубок ниток рядом. До подарка, который можно вручить маме, ещё далеко.", "Only the unfinished scarf and a ball of yarn remain in the window. It's still far from being a gift you can give your mother.",
                "Я так долго ждал этот шарф... Хотел, чтобы мама надела его после смены.", "I've waited so long for this scarf... I wanted Mom to wear it after her shift.",
                "Мне нечем закончить работу и нечего тебе вручить. Сегодня лавка закрывается. Я подвёл тебя.", "I have nothing to finish the work with and nothing to give you. The shop is closing today. I let you down.",
                "Понимаю... Жаль, что не успели. С Рождеством.", "I understand... It's a shame we ran out of time. Merry Christmas.",
                "Миша уходит без подарка. Хозяин остаётся один в пустой лавке.", "Misha leaves without a gift. The shopkeeper is left alone in the empty shop.",
                "Хозяин гасит гирлянды, гасит свет и закрывает дверь в последний раз.", "The shopkeeper turns off the garlands and lights, then closes the door for the last time.",
                "На улице Миша останавливается и оглядывается на тёмное окно лавки.", "Outside, Misha stops and looks back at the shop's dark window.",
                "Подарок для мамы так и остался незавершённым. Лавка, потерявшая доверие покупателей, больше не откроется.", "The gift for his mother remains unfinished. The shop, having lost its customers' trust, will never open again.",
                "Ошибки и недовольные покупатели лишили лавку выручки и доверия.\nШарф для мамы остался незавершённым: Миша ушёл без подарка,\nа маленькая рождественская лавка закрылась навсегда.", "Mistakes and unhappy customers cost the shop its income and trust.\nThe scarf for Misha's mother remains unfinished: he left without a gift,\nand the little Christmas shop closed forever.",

                // Quality check.
                "ПОСЛЕДНИЙ ШТРИХ", "THE FINAL TOUCH",
                "Подарок почти готов — осталось немного!", "The gift is almost ready—just a little more!",
                "РОЖДЕСТВЕНСКИЙ ПОДАРОК", "CHRISTMAS GIFT",
                "ПОПРАВЬ БАНТИК", "FIX THE BOW",
                "Перетащи бантик на пересечение лент сверху крышки.", "Drag the bow to where the ribbons cross on top of the lid.",
                "ПРИКРЕПИ ОТКРЫТКУ", "ATTACH THE CARD",
                "ЗАКЛЕЙ СТЫК КРЫШКИ", "SEAL THE LID EDGE",
                "Нажми на отметку, чтобы закрепить скотч на ребре коробки.", "Click the marker to attach tape to the edge of the box.",
                "Прочитай подсказку — отсчёт начнётся с первого действия!", "Read the hint—the timer starts with your first action!",
                "Время пошло! Последний штрих — у тебя получится.", "The timer has started! One final touch—you can do it.",
                "ЧУТЬ МИМО — попробуй ещё раз!", "A LITTLE OFF — try again!",
                "ОТЛИЧНО! Последний штрих на месте.", "GREAT! The final touch is in place.",
                "ПОДАРОК ГОТОВ!", "THE GIFT IS READY!",
                "Идеально упаковано! ", "Perfectly wrapped! ",
                "Аккуратность: +", "Neatness: +",
                "Основная награда за заказ сохранена.", "The main order reward is preserved.",

                // Packing puzzle (IMGUI).
                "Перетащите фрагменты в коробку.", "Drag the pieces into the box.",
                "ЯЧЕЙКИ  ", "CELLS  ",
                "     •     ФИГУРЫ  ", "     •     PIECES  ",
                "ПОВОРОТ НА 90°:  R  /  ПРОБЕЛ  /  ПРАВАЯ КНОПКА МЫШИ", "ROTATE 90°:  R  /  SPACE  /  RIGHT MOUSE BUTTON",
                "ВЫНУТЬ ФИГУРУ: ПЕРЕТАЩИ ЗА КРАЙ КОРОБКИ     •     V — ПРОВЕРКА", "REMOVE A PIECE: DRAG IT OUTSIDE THE BOX     •     V — CHECK",
                "КОРОБКА ЗАПОЛНЕНА", "BOX COMPLETE",
                "Все подарки аккуратно уложены.\nНи одной пустой клеточки!", "All gifts are neatly packed.\nNot a single empty cell!",
                "ИДЕАЛЬНАЯ УПАКОВКА  •  ", "PERFECT PACKING  •  ",
                "Перетащите все фрагменты в коробку.", "Drag all pieces into the box.",
                "Нет фрагментов для упаковки.", "There are no pieces to pack.",
                "Размещено фрагментов: ", "Pieces placed: ",
                "Коробка заполнена не полностью: осталось пустых ячеек — ", "The box is not completely filled. Empty cells remaining: ",
                "Есть наложения или фрагмент выходит за границы коробки.", "Pieces overlap or extend beyond the box.",
                "Все фрагменты помещены. Коробка заполнена!", "All pieces are in place. The box is full!",

                // Order events and other dynamic labels.
                "СРОЧНЫЙ ЗАКАЗ", "URGENT ORDER",
                "Следующему покупателю нужен подарок к празднику без промедления. Подготовь красивую упаковку и учти вкусы покупателя.", "The next customer needs a gift for the holiday without delay. Prepare beautiful wrapping and consider their preferences.",
                "ЗАДАЧА: совпади со всеми 3 предпочтениями в оформлении. НАГРАДА: +8 монет за идеальную упаковку.", "TASK: match all 3 wrapping preferences. REWARD: +8 coins for perfect wrapping.",
                "СЧАСТЛИВЫЙ ПОКУПАТЕЛЬ", "HAPPY CUSTOMER",
                "Покупатель улыбнулся: «Такой красивый подарок — настоящее рождественское чудо. Спасибо!»", "The customer smiled: “Such a beautiful gift—a true Christmas miracle. Thank you!”",
                "ЗАКАНЧИВАЕТСЯ ЛЕНТА", "RIBBON RUNNING LOW",
                "Запас упаковочной ленты почти закончился. На один заказ её хватит только на самый аккуратный вариант.", "The wrapping ribbon is almost gone. There is only enough for one order, so make it count.",
                "ЭФФЕКТ НА 1 ЗАКАЗ: бонус за оформление будет начислен только при совпадении всех 3 предпочтений. Основная награда за заказ не меняется.", "EFFECT FOR 1 ORDER: the wrapping bonus is awarded only when all 3 preferences match. The main order reward is unchanged.",
                "РОЖДЕСТВЕНСКИЙ СЮРПРИЗ", "CHRISTMAS SURPRISE",
                "Под прилавком нашлась маленькая коробочка с монетами. Похоже, Рождество приготовило приятный подарок для мастерской!", "A little box of coins was found under the counter. It seems Christmas has a pleasant gift for the workshop!",
                "Покупатели напевают рождественскую песню, а в мастерской становится особенно уютно. Кажется, впереди ещё один удачный заказ.", "Customers hum a Christmas song, making the workshop feel extra cozy. It looks like another successful order is ahead.",
                "БОНУС: +", "BONUS: +",

                // Gift names, customer names, and order data.
                "Ной", "Noah",
                "Эмма", "Emma",
                "Оливер", "Oliver",
                "Итан", "Ethan",
                "Лили", "Lily",
                "Мия", "Mia",
                "Ава", "Ava",
                "Фрея", "Freya",
                "Тео", "Theo",
                "Миша", "Misha",
                "ПОДАРОК", "GIFT",
                "ЛЕДЕНЕЦ", "CANDY CANE",
                "МИШКА", "TEDDY BEAR",
                "СНЕЖНЫЙ ШАР", "SNOW GLOBE",
                "ШАРФ", "SCARF",
                "снежный шар", "snow globe",
                "сладости", "sweets",
                "Я готовлю подарок для мамы. Пожалуйста, бережно уложи мишку и снежный шар.", "I'm preparing a gift for my mother. Please place the teddy bear and snow globe carefully.",
                "Нужны нежно-розовая бумага, нежно-розовая лента и открытка «С теплом и любовью!»", "I need soft pink wrapping paper, a soft pink ribbon, and the card \"With warmth and love!\"",
                "Моя дочка обожает снег и зиму.", "My daughter loves snow and winter.",
                "Небольшой сюрприз для моей сестры. Положи подарок и леденец в коробку аккуратно.", "A little surprise for my sister. Please place the gift and candy cane neatly in the box.",
                "Нужны красная бумага, большая красная лента и открытка «Пусть мечты сбываются!»", "I need red wrapping paper, a large red ribbon, and the card \"May your dreams come true!\"",
                "Моя сестра очень любит сладости.", "My sister really loves sweets.",
                "Эти подарки для дедушки. Ему понравятся мишка, подарок и сладкий леденец.", "These gifts are for my grandpa. He will love the teddy bear, gift, and sweet candy cane.",
                "Нужны золотая бумага, классическая зелёная лента и открытка «Счастливого Рождества!»", "I need gold wrapping paper, a classic green ribbon, and the card \"Merry Christmas!\"",
                "Дедушка любит мягкие и уютные вещи.", "Grandpa loves soft and cozy things.",
                "Мне нужен зимний набор из мишки и леденца. Сделай упаковку аккуратной.", "I need a winter set with a teddy bear and a candy cane. Please wrap it neatly.",
                "Нужны красная бумага, большая золотая лента и открытка «Радости и чудес!»", "I need red wrapping paper, a large gold ribbon, and the card \"Joy and wonder!\"",
                "Мой брат давно мечтает о мягком друге, которого можно обнимать.", "My brother has long wished for a soft friend he can hug.",
                "Хочу порадовать семью. Упакуй мишку и красивый подарок.", "I want to surprise my family. Please wrap a teddy bear and a lovely gift.",
                "Мама любит хранить памятные вещи и красивые сюрпризы.", "Mom loves keeping keepsakes and beautiful surprises.",
                "Пожалуйста, собери для моей подруги снежный шар и леденец. Ничего не забудь!", "Please pack a snow globe and a candy cane for my friend. Don't forget anything!",
                "Подруга всегда выбирает сладкое угощение к чаю.", "My friend always chooses a sweet treat with her tea.",
                "Рождество уже близко! Собери подарок, леденец и снежный шар для праздничного сюрприза.", "Christmas is almost here! Pack a gift, a candy cane, and a snow globe for a festive surprise.",
                "Хочу подарить близкому человеку кусочек зимней сказки.", "I want to give someone dear a little piece of winter magic.",
                "Мне нужен всего один подарок. Пожалуйста, положи его точно в центр коробки.", "I only need one gift. Please place it right in the center of the box.",
                "Папа особенно любит небольшие сюрпризы в праздничной упаковке.", "Dad especially loves little surprises in festive wrapping.",
                "Последний заказ перед Рождеством: мишка, снежный шар и подарок. Сделай его особенным!", "The last order before Christmas: a teddy bear, a snow globe, and a gift. Make it special!",
                "Младший брат души не чает в плюшевых друзьях.", "My little brother absolutely adores plush friends.",
                "Хочу подарить маме-медсестре тёплый шарф. Она всегда отдаёт мне свой, когда на улице холодно.", "I want to give my mother, who is a nurse, a warm scarf. She always gives me hers when it's cold outside.",
                "Для мамы нужны золотая бумага, большая золотая лента и открытка «С теплом и любовью!»", "For Mom, use gold wrapping paper, a large gold ribbon, and the card \"With warmth and love!\"",
                "Нужны зелёная бумага, большая красная лента и открытка «Пусть мечты сбываются!»", "I need green wrapping paper, a large red ribbon, and the card \"May your dreams come true!\"",
                "Нужны золотая бумага, классическая зелёная лента и открытка «Радости и чудес!»", "I need gold wrapping paper, a classic green ribbon, and the card \"Joy and wonder!\"",
                "Нужны красная бумага, классическая зелёная лента и открытка «Счастливого Рождества!»", "I need red wrapping paper, a classic green ribbon, and the card \"Merry Christmas!\"",
                "Нужны синяя бумага, большая золотая лента и открытка «Пусть мечты сбываются!»", "I need blue wrapping paper, a large gold ribbon, and the card \"May your dreams come true!\"",
            };

            for (int i = 0; i + 1 < entries.Length; i += 2)
            {
                if (!result.ContainsKey(entries[i]))
                    result.Add(entries[i], entries[i + 1]);
            }

            return result;
        }
    }
}