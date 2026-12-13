using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SRMultiplayer
{
    // Use the original Russian strings as keys for messages exchanged between players.
    // Translate on the receiving machine. Chat text and player names are never keys.
    public static class Loc
    {
        private const string Setting = "SRMP_Language";
        public static string Preference { get; private set; } = "auto";
        public static string Language { get; private set; } = "en";
        private static ResourceBundle pedia;

        public static void Initialize()
        {
            string saved = PlayerPrefs.GetString(Setting, "auto");
            Preference = saved == "ru" || saved == "en" ? saved : "auto";
            FollowGame();
        }

        public static void Select(string preference)
        {
            if (preference != "ru" && preference != "en" && preference != "auto") return;
            Preference = preference;
            PlayerPrefs.SetString(Setting, preference);
            PlayerPrefs.Save();
            FollowGame();
        }

        internal static void FollowGame()
        {
            string language = Preference;
            if (language == "auto")
            {
                var game = SRSingleton<GameContext>.Instance;
                if (game == null || game.MessageDirector == null) return;
                var culture = game.MessageDirector.GetCulture();
                if (culture == null) return;
                language = culture.TwoLetterISOLanguageName == "ru" ? "ru" : "en";
            }
            if (Language == language) return;
            Language = language;
            pedia = null;
            if (ChatUI.Instance != null) ChatUI.Instance.RefreshLanguage();
        }

        public static string T(string key) =>
            Language == "en" && English.TryGetValue(key, out string text) ? text : key;

        internal static string Error(string key) =>
            key != null && English.ContainsKey(key) ? T(key) : T("Ошибка соединения. Подробности в SRMP/Logs.");

        internal static string PediaTitle(PediaDirector.Id id)
        {
            string key = "t." + id.ToString().ToLowerInvariant();
            var director = SRSingleton<GameContext>.Instance.MessageDirector;
            if (pedia == null)
                pedia = ResourceBundle.GetBundle(director.msgPath, "pedia",
                    CultureInfo.GetCultureInfo(Language), director.fallbackLang);
            return pedia?.GetString(key) ?? director.GetBundle("pedia").Get(key);
        }

        private static readonly Dictionary<string, string> English = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Не найдены анимации. Закройте игру и повторно запустите установщик SRMP+.", "Animations unavailable. Close the game and run the SRMP+ installer again." },
            { "История команд пуста", "Command history is empty" },
            { "Дом", "Home" },
            { "Неофициальный форк. Распространяется по GNU GPL v3 без гарантий. См. LICENSE.txt и CREDITS.md.", "Unofficial fork. Redistributed under GNU GPL v3 without warranty. See LICENSE.txt and CREDITS.md." },
            { "Сначала загрузите ферму.", "Load a ranch first." },
            { "F3  Развернуть", "F3  Expand" },
            { "F3  Кратко", "F3  Compact" },
            { "F4  Развернуть", "F4  Expand" },
            { "F4  Свернуть", "F4  Collapse" },
            { "Подключаемся к хосту…", "Connecting to the host…" },
            { "Отменить", "Cancel" },
            { "Сменить ник", "Change name" },
            { "Выбрать ник", "Choose name" },
            { "Хост", "Host" },
            { "Гость", "Guest" },
            { "Ник", "Nickname" },
            { "Открыть через Steam", "Host via Steam" },
            { "Открыть по TCP", "Host via TCP" },
            { "Ник в игре", "Nickname" },
            { "До 30 знаков. Буквы, цифры, пробел, дефис и подчёркивание.", "Up to 30 characters. Letters, numbers, spaces, hyphens and underscores." },
            { "Сохранить", "Save" },
            { "Отмена", "Cancel" },
            { "Войти в игру", "Join a game" },
            { "Код Steam, 7 знаков в локальной сети или адрес вида IP:порт#код", "Steam code, 7-character LAN code or IP:port#code" },
            { "Вставить", "Paste" },
            { "Подключиться", "Join" },
            { "Как пригласить друзей?", "How do I invite friends?" },
            { "Открыть ферму для друзей", "Invite friends to your ranch" },
            { "Напрямую", "Direct" },
            { "Гости должны быть в вашем списке друзей Steam.", "Guests must be on your Steam friends list." },
            { "Локальная сеть, VPN или доступный IP.", "LAN, VPN or a reachable IP address." },
            { "Steam недоступен. Можно играть по локальной сети, через VPN или по IP.", "Steam is unavailable. Use LAN, a VPN or an IP address." },
            { "Порт TCP", "TCP port" },
            { "Открыть игру", "Host game" },
            { "Введите порт от 1 до 65535", "Enter a port from 1 to 65535" },
            { "Скопировано", "Copied" },
            { "Копировать", "Copy" },
            { "Код Steam", "Steam code" },
            { "Код локальной сети", "LAN code" },
            { "Автопоиск недоступен. Передайте полный адрес с кодом.", "Discovery unavailable. Share the full address with the code." },
            { "Приглашения по IP", "IP invitations" },
            { "Отправьте свой IP в формате IP:{0}#{1}", "Share your address as IP:{0}#{1}" },
            { "Выберите адрес сети, общей с гостем.", "Choose a network you share with the guest." },
            { "Вы в гостях · ", "Connected via · " },
            { "Игроки  ", "Players  " },
            { " · хост", " · host" },
            { " · вы", " · you" },
            { "Да", "Yes" },
            { "Нет", "No" },
            { "Исключить", "Kick" },
            { "Чтобы завершить сеанс, выберите «Сохранить и выйти» в меню игры.", "To leave, select Save & Quit in the game menu." },
            { "Как стать хостом", "How to host a game" },
            { "1. Создайте ферму или загрузите сохранение. Откройте меню паузы.", "1. Create a ranch or load a save. Open the pause menu." },
            { "2. В панели SRMP+ выберите способ связи и нажмите «Открыть игру».", "2. Select a connection type in SRMP+ and click Host game." },
            { "3. Отправьте друзьям код Steam или код локальной сети. Для VPN и прямого подключения скопируйте адрес целиком вместе с кодом.", "3. Share your Steam or LAN code. For a VPN or direct connection, copy the full address including the code." },
            { "Сверьте версию SRMP+ и моды. В Steam добавьте друг друга в друзья. Отправляйте код только тем, кому доверяете.", "Check that everyone has the same SRMP+ version and mods. Add each other on Steam. Only share the code with people you trust." },
            { "Назад", "Back" },
            { "Сетевая игра", "Multiplayer" },
            { "Хост исключил вас из игры.", "The host removed you from the game." },
            { "Разные версии SRMP+. У вас {0}, у хоста {1}.", "SRMP+ version mismatch. You have {0}, the host has {1}." },
            { "Различается набор модов. Проверьте ", "Different mods installed. Check " },
            { "Различается набор дополнений. Проверьте ", "Different DLC installed. Check " },
            { "Не удалось подключиться к хосту.", "Could not connect to the host." },
            { "Понятно", "OK" },
            { "Ошибка синхронизации мира. Проверьте версии игры и модов.", "World sync failed. Check your game and mod versions." },
            { "Не удалось загрузить мир.", "Could not load the world." },
            { "Хост не отвечает. Проверьте приглашение и сеть.", "The host is not responding. Check your invitation and network." },
            { "Не удалось прочитать вакпак. Файлы сохранены без изменений.", "Could not read the vacpack. Your files were left unchanged." },
            { "Вы подключились к игре.", "You joined the game." },
            { "Вы открыли игру для друзей.", "Your game is open to friends." },
            { "Не удалось синхронизировать данные игрока.", "Could not sync player data." },
            { "Недопустимый ник.", "Invalid nickname." },
            { "Игрок с этим профилем уже в комнате. У каждого должен быть свой SRMP/userdata.json.", "This profile is already in the room. Each player needs their own SRMP/userdata.json." },
            { "Исчерпаны номера игроков. Хосту нужно заново открыть мир.", "No player IDs left. The host needs to reopen the world." },
            { "Истекло время подключения к комнате.", "Connection to the room timed out." },
            { "Не удалось сохранить позицию игрока {0}.", "Could not save the position of {0}." },
            { "Хост закрыл комнату.", "The host closed the room." },
            { "Не удалось сохранить вакпак. Проверьте свободное место на диске.", "Could not save the vacpack. Check your free disk space." },
            { "Укажите порт от 1 до 65535.", "Enter a port from 1 to 65535." },
            { "Введите 7 символов кода или приглашение вида IP:порт#код.", "Enter a 7-character code or an invitation in the form IP:port#code." },
            { "Проверьте IPv4-адрес и порт в приглашении.", "Check the IPv4 address and port in your invitation." },
            { "Комната в локальной сети не найдена. Проверьте код или вставьте полное приглашение.", "LAN room not found. Check the code or paste the full invitation." },
            { "Нет связи с хостом. Проверьте адрес, порт и настройки сети.", "Cannot reach the host. Check the address, port and network settings." },
            { "Истекло время ожидания ответа.", "Timed out waiting for a response." },
            { "Соединение прервано.", "Connection lost." },
            { "Укажите ник в меню SRMP+.", "Enter a nickname in the SRMP+ menu." },
            { "Отсутствует идентификатор игрока. Проверьте файл SRMP/userdata.json.", "Missing player ID. Check SRMP/userdata.json." },
            { "Не удалось открыть TCP-порт. Выберите другой порт.", "Could not open the TCP port. Choose a different port." },
            { "Ошибка соединения. Подробности в SRMP/Logs.", "Connection error. See SRMP/Logs for details." },
            { "Проверьте код приглашения и версию SRMP+.", "Check your invitation code and SRMP+ version." },
            { "Не удалось отправить данные.", "Could not send data." },
            { "Истекло время проверки кода.", "Timed out verifying the code." },
            { "Хост отклонил подключение. Проверьте код и свободные места.", "The host rejected the connection. Check the code and available slots." },
            { "Запустите игру из Steam в сетевом режиме или выберите локальную сеть.", "Launch the game through Steam in online mode or choose LAN." },
            { "Неверный код Steam. Скопируйте приглашение целиком.", "Invalid Steam code. Copy the full invitation." },
            { "Соединение через Steam закрыто.", "Steam connection closed." },
            { "Сеанс уже запущен или закрыт.", "The session is already running or has ended." },
            { "Steam не смог открыть комнату. Проверьте подключение к Steam.", "Steam could not open a room. Check your Steam connection." },
            { "Это ваш собственный код Steam.", "This is your own Steam code." },
            { "Проверьте код и добавьте хоста в друзья Steam.", "Check the code and add the host as a friend on Steam." },
            { "Steam не смог начать подключение. Проверьте код и статус хоста.", "Steam could not connect. Check the code and the host’s status." },
            { "Steam не подтвердил личность игрока.", "Steam could not verify the player’s identity." },
            { "Не удалось подключиться через Steam. Проверьте код и доступность комнаты.", "Could not connect via Steam. Check the code and room availability." },
            { "Хост не отвечает через Steam. Проверьте код и повторите попытку.", "No response from the host via Steam. Check the code and try again." },
            { "Не удалось отправить данные через Steam.", "Could not send data via Steam." },
            { "Получен неверный пакет Steam.", "Invalid Steam packet received." },
            { "Вакпак восстановлен из резервной копии.", "Vacpack restored from backup." },
            { "Консоль запущена", "Console Started" },
            { "Повторений сообщения: ", "Repeated messages: " },
            { "Команда cheat money <количество>", "Usage: cheat money <amount>" },
            { "Команда cheat keys <количество>", "Usage: cheat keys <amount>" },
            { "Команда cheat spawn <ID> (<количество>)", "Usage: cheat spawn <id> (<amount>)" },
            { "Доступные команды", "Available sub commands:" },
            { "cheat money <количество>", "cheat money <amount>" },
            { "cheat keys <количество>", "cheat keys <amount>" },
            { "cheat spawn <ID> (<количество>)", "cheat spawn <id> (<amount>)" },
            { "Команда tp [имя игрока] <назначение>", "Usage: tp <(optional)target:username> <destination>" },
            { "Место назначения не найдено", "Destination not found" },
            { "Игрок не найден", "Target Player not found" },
            { "Игроки", "Players:" },
            { "Команда sleep <часы>", "Usage: sleep <hours>" },
            { "Показ стека включён", "Stack Trace Information Enabled" },
            { "Показ стека выключен", "Stack Trace Information Disabled" },
            { "Неизвестный тип сообщений", "Unknown log type" },
            { "Доступные типы ", "Valid Types: " },
            { "Команда console <enable/disable> <тип сообщений>", "Usage: console <enable/disable> <feedbackType>" },
            { " создать не удалось", " can not be spawned" },
            { " не найдено. ", " not found. " },
            { " Возможно, вы имели в виду один из этих вариантов?", " Did you mean one of these?" },
            { " — сообщения включены", " Messages Enabled" },
            { " — сообщения выключены", " Messages Disabled" },
            { " — вывод журнала включён", " Log Messages Enabled" },
            { " — вывод журнала выключен", " Log Messages Disabled" },
            { "Перемещение игрока {0} в {1}", "Teleporting {0} to {1}" },
            { "Продолжительность сна в часах — {0}", "Sleeping for {0} hours" },
            { "Как в игре", "Auto" },
            { "[Система] ", "[System] " },
            { "{0} зашёл в игру.", "{0} joined the game." },
            { "{0} вышел из игры.", "{0} left the game." },
            { "{0} открыл запись «{1}» в Слаймопедии.", "{0} unlocked “{1}” in the Slimepedia." },
        };
    }
}
