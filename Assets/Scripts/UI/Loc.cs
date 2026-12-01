using System;
using System.Collections.Generic;
using UnityEngine;

namespace IslandOfWar.UI
{
    /// <summary>
    /// Локализация интерфейса и игры (EN / RU). Ключ - английская строка, значение - перевод.
    /// Loc.T("Wood") вернёт "Дерево" при русском языке. Язык хранится в PlayerPrefs.
    /// </summary>
    public static class Loc
    {
        public static event Action Changed;

        const string PrefKey = "iow_lang";
        static bool ru;
        static bool init;
        static readonly Dictionary<string, string> RuMap = BuildRu();

        static void Init()
        {
            if (init) return;
            init = true;
            ru = PlayerPrefs.GetInt(PrefKey, 0) == 1; // по умолчанию английский
        }

        public static bool IsRussian { get { Init(); return ru; } }
        public static string Code { get { return IsRussian ? "RU" : "EN"; } }

        public static void SetRussian(bool value)
        {
            Init();
            if (ru == value) return;
            ru = value;
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            if (Changed != null) Changed();
        }

        public static void Toggle() { Init(); SetRussian(!ru); }

        public static bool Has(string en) { return !string.IsNullOrEmpty(en) && RuMap.ContainsKey(en); }

        public static string T(string en)
        {
            Init();
            if (!ru || string.IsNullOrEmpty(en)) return en;
            string r;
            return RuMap.TryGetValue(en, out r) ? r : en;
        }

        public static string F(string en, params object[] args)
        {
            return string.Format(T(en), args);
        }

        static Dictionary<string, string> BuildRu()
        {
            var d = new Dictionary<string, string>();

            // --- загрузка
            d["Tactical Strategy"] = "Тактическая стратегия";
            d["ISLAND"] = "ОСТРОВ";
            d["OF WAR"] = "ВОЙНЫ";
            d["ISLAND OF WAR"] = "ОСТРОВ ВОЙНЫ";
            d["Initializing systems..."] = "Инициализация систем...";
            d["Loading assets..."] = "Загрузка ресурсов...";
            d["Connecting to network..."] = "Подключение к сети...";
            d["Validating session..."] = "Проверка сессии...";
            d["Preparing battlefield..."] = "Подготовка поля боя...";
            d["Ready."] = "Готово.";
            d["Loading battlefield..."] = "Загрузка поля боя...";
            d["Building the island..."] = "Построение острова...";
            d["Connecting to match..."] = "Подключение к матчу...";
            d["Deploying forces..."] = "Развёртывание войск...";

            // --- ник
            d["Identify Yourself"] = "Представьтесь";
            d["Enter your commander designation"] = "Введите позывной командира";
            d["Nickname"] = "Никнейм";
            d["Enter text..."] = "Введите текст...";
            d["Continue"] = "Продолжить";
            d["Minimum 2 characters required"] = "Минимум 2 символа";

            // --- главное меню
            d["Commander"] = "Командир";
            d["Commander: {0}"] = "Командир: {0}";
            d["Main Menu"] = "Главное меню";
            d["Multiplayer"] = "Мультиплеер";
            d["Statistics"] = "Статистика";
            d["Settings"] = "Настройки";
            d["Game Rules"] = "Правила игры";
            d["Exit"] = "Выход";
            d["Strategic Warfare"] = "Стратегическая война";
            d["Online"] = "В сети";
            d["Offline"] = "Не в сети";
            d["NO ACTIVE SESSION"] = "НЕТ АКТИВНОЙ СЕССИИ";
            d["SERVER: {0} — PING: {1}ms"] = "СЕРВЕР: {0} — ПИНГ: {1} мс";

            // --- лобби
            d["Select your operation"] = "Выберите операцию";
            d["Operation A"] = "Операция A";
            d["Operation B"] = "Операция B";
            d["Create Lobby"] = "Создать лобби";
            d["Join Lobby"] = "Войти в лобби";
            d["Host a new game session as commander"] = "Создайте новую игру в роли командира";
            d["Connect to an existing session via IP"] = "Подключитесь к игре по IP";
            d["Configure your game session"] = "Настройте игровую сессию";
            d["Port"] = "Порт";
            d["Your IP"] = "Ваш IP";
            d["Copy IP"] = "Копировать IP";
            d["Copied"] = "Скопировано";
            d["Connect to an active session"] = "Подключение к активной сессии";
            d["Server IP"] = "IP сервера";
            d["e.g. 192.168.1.100"] = "напр. 192.168.1.100";
            d["Connect"] = "Подключиться";
            d["Connecting..."] = "Подключение...";
            d["War Room"] = "Штаб";
            d["Session active — {0}/{1} players"] = "Сессия активна — игроков: {0}/{1}";
            d["Connected Players"] = "Подключённые игроки";
            d["Waiting for players to join..."] = "Ожидание игроков...";
            d["Waiting for host to start..."] = "Ожидание старта от хоста...";
            d["Start Game"] = "Начать игру";
            d["— Awaiting..."] = "— Ожидание...";
            d["(you)"] = "(вы)";
            d["HOST"] = "ХОСТ";
            d["PLAYER"] = "ИГРОК";
            d["Server Closed"] = "Сервер закрыт";
            d["Connection lost"] = "Соединение потеряно";
            d["The session was closed by the host or the server is unreachable."] = "Сессия закрыта хостом или сервер недоступен.";
            d["Ok"] = "Ок";

            // --- статистика
            d["Hours Played"] = "Часов в игре";
            d["Number of Wins"] = "Побед";
            d["Number of Losses"] = "Поражений";
            d["Win Percentage"] = "Процент побед";
            d["Recent Matches"] = "Последние матчи";
            d["hrs"] = "ч";
            d["W"] = "В";
            d["L"] = "П";
            d["WIN"] = "ПОБЕДА";
            d["LOSS"] = "ПОРАЖ.";

            // --- настройки
            d["System configuration"] = "Системные настройки";
            d["Audio"] = "Звук";
            d["Music Volume"] = "Громкость музыки";
            d["Effects Volume"] = "Громкость эффектов";
            d["Display"] = "Экран";
            d["Fullscreen Mode"] = "Полный экран";
            d["Screen Resolution"] = "Разрешение экрана";
            d["Profile"] = "Профиль";
            d["Change Nickname"] = "Сменить никнейм";

            // --- правила
            d["Island of War — Field Manual"] = "Остров войны — полевой устав";
            d["Open full rules (PDF)"] = "Открыть полные правила (PDF)";
            d["Island"] = "Остров";
            d["A big island: a central cross, four corner lobes and bridges between them. Up to 4 commanders start in the corner bases."] =
                "Большой остров: центральный крест, четыре угловые лопасти и мосты между ними. До 4 командиров стартуют в угловых базах.";
            d["Workers"] = "Рабочие";
            d["Send workers to zones you own; moving takes one tick. A base has three slots: wood, food and iron. Hire a worker for 8 wood + 8 food."] =
                "Отправляйте рабочих в свои зоны; переезд занимает один тик. На базе три слота: дерево, еда и железо. Рабочий стоит 8 дерева + 8 еды.";
            d["Warriors"] = "Воины";
            d["Train an idle worker into a warrior for 5 iron (one tick). Warriors wait in the rear at your base."] =
                "Свободного рабочего можно обучить воином за 5 железа (один тик). Воины ждут в тылу на вашей базе.";
            d["Zones"] = "Зоны";
            d["Open a zone adjacent to your territory: 15 wood (wood zone), 15 food + 10 wood (food zone), 15 iron + 10 wood (iron zone). Opening any central zone costs 40 wood + 40 food + 40 iron and opens all five. You may garrison warriors from your base instantly."] =
                "Откройте зону рядом с вашей территорией: 15 дерева (лес), 15 еды + 10 дерева (еда), 15 железа + 10 дерева (железо). Любая центральная зона стоит 40 дерева + 40 еды + 40 железа и открывает сразу все пять. Гарнизон из воинов с базы ставится мгновенно.";
            d["Army"] = "Армия";
            d["Warriors move between adjacent zones in one tick and don't defend while travelling. Sending them into a zone opened by another commander starts a battle: every warrior kills one defender. If attackers survive (or nobody defends), they capture the zone and its workers flee home."] =
                "Воины переезжают между соседними зонами за один тик и в пути территорию не защищают. Отправка в зону другого командира начинает бой: каждый воин убивает одного защитника. Если нападающие уцелели (или защитников нет), они захватывают зону, а её рабочие уходят на базу.";
            d["Harvest"] = "Добыча";
            d["Every tick each worker yields 3 food, 1 wood or 1 iron, depending on the zone."] =
                "Каждый тик рабочий приносит 3 еды, 1 дерево или 1 железо, в зависимости от зоны.";
            d["Hunger"] = "Голод";
            d["Each worker and warrior eats 1 food per tick. Without food the population starves."] =
                "Каждый рабочий и воин съедает 1 еду за тик. Без еды население вымирает: сначала воины, затем рабочие.";
            d["Defeat"] = "Поражение";
            d["A commander with no workers left, or whose base is captured, is eliminated."] = "Командир, у которого не осталось рабочих или чья база захвачена, выбывает из игры.";

            // --- HUD
            d["Iron"] = "Железо";
            d["Wood"] = "Дерево";
            d["Food"] = "Еда";
            d["Next tick"] = "След. тик";
            d["Chat"] = "Чат";
            d["Type a message..."] = "Введите сообщение...";
            d["Idle"] = "Свободно";
            d["Moving"] = "В пути";
            d["Training"] = "Обучение";
            d["Hire worker"] = "Нанять рабочего";
            d["Train warrior"] = "Обучить воина";
            d["{0} wood + {1} food"] = "{0} дерева + {1} еды";
            d["{0} iron · {1} tick"] = "{0} железа · {1} тик";
            d["8 wood + 8 food"] = "8 дерева + 8 еды";
            d["5 iron · 1 tick"] = "5 железа · 1 тик";
            d["Controls"] = "Управление";
            d["H  hide"] = "H  скрыть";
            d["LMB"] = "ЛКМ";
            d["RMB drag"] = "ПКМ + мышь";
            d["Wheel"] = "Колесо";
            d["Space"] = "Пробел";
            d["Select zone"] = "Выбрать зону";
            d["Move camera"] = "Двигать камеру";
            d["Zoom"] = "Масштаб";
            d["Go to my base"] = "К моей базе";
            d["Next commander"] = "След. командир";
            d["Open chat"] = "Открыть чат";
            d["Menu"] = "Меню";
            d["SPECTATING   ·   TAB: NEXT COMMANDER"] = "НАБЛЮДЕНИЕ   ·   TAB: СЛЕД. КОМАНДИР";
            d["Defeated"] = "Поражение";
            d["Your colony has collapsed"] = "Ваша колония пала";
            d["All of your workers are gone. You can keep watching the match or return to the menu."] =
                "Все ваши рабочие погибли. Можно наблюдать за матчем или вернуться в меню.";
            d["Back to Menu"] = "В меню";
            d["Spectate"] = "Наблюдать";

            // --- панель зоны
            d["Selected zone"] = "Выбранная зона";
            d["Owner"] = "Владелец";
            d["Unclaimed zone"] = "Свободная зона";
            d["Garrison"] = "Гарнизон";
            d["Open Zone"] = "Открыть зону";
            d["Not adjacent to your territory"] = "Не граничит с вашей территорией";
            d["Send warriors"] = "Отправить воинов";
            d["Count"] = "Количество";
            d["Send"] = "Отправить";
            d["BASE ZONE"] = "ЗОНА БАЗЫ";
            d["RESOURCE ZONE"] = "РЕСУРСНАЯ ЗОНА";
            d["CENTER ZONE"] = "ЦЕНТРАЛЬНАЯ ЗОНА";
            d["BRIDGE"] = "МОСТ";
            d["Unclaimed"] = "Не занята";
            d["Neutral"] = "Нейтральная";
            d["Player {0}"] = "Игрок {0}";
            d["WOOD"] = "ДЕРЕВО";
            d["FOOD"] = "ЕДА";
            d["IRON"] = "ЖЕЛЕЗО";
            d["on the way"] = "в пути";
            d["wood"] = "дерева";
            d["food"] = "еды";
            d["iron"] = "железа";
            d["Free"] = "Бесплатно";
            d["Base"] = "База";
            d["Bridge"] = "Мост";
            d["Resource"] = "Ресурс";
            d["Center"] = "Центр";
            d["Tactical"] = "Тактическая";
            d["No adjacent zones of yours"] = "Нет соседних ваших зон";
            d["Opens all 5 center zones"] = "Открывает все 5 центральных зон";
            d["s"] = "с";
            d["Attack"] = "Атаковать";
            d["Language"] = "Язык";
            d["{0} captured {1} from {2}  [{3} vs {4}]"] = "{0} захватил {1} у {2}  [{3} против {4}]";
            d["{0} attacked {1} of {2}: the defenders held  [{3} vs {4}]"] = "{0} атаковал {1} ({2}): защитники устояли  [{3} против {4}]";
            d["{0} was eliminated"] = "{0} выбывает из игры";

            return d;
        }
    }
}
