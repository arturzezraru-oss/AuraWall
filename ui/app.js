(function () {
  var appState = null;
  var monitors = [];
  var fileSizes = {};
  var previewUrls = {};
  var thumbUrls = {};
  var thumbCapturedSet = {};
  var thumbQueue = [];
  var thumbQueueActive = false;
  var thumbCaptureFrame = null;
  var thumbCaptureVideo = null;
  var selectedWpId = null;
  var activeCategory = 'Все';
  var editingSceneId = '';
  var currentAmbientUrl = '';
  var uiHidden = false;
  var toastTimer = null;
  var pendingRemoteUrl = '';
  var bootDismissed = false;
  var ambientAllowed = false;
  var pendingAmbientWp = null;

  var I18N_LOCALE = {
    uk: 'uk-UA', ru: 'ru-RU', en: 'en-US', pl: 'pl-PL', de: 'de-DE',
    fr: 'fr-FR', es: 'es-ES', it: 'it-IT', ja: 'ja-JP', ko: 'ko-KR'
  };

  var I18N_CATS = {
    uk: { 'Все': 'Усі', '★ Избранное': '★ Обране', 'Живые': 'Живі', 'Обычные': 'Звичайні', 'Шейдеры': 'Шейдери', 'Аудио-реактивные': 'Аудіо-реактивні', 'Интерактивные': 'Інтерактивні', 'Виджеты': 'Віджети', 'Видео': 'Відео', 'Изображения': 'Зображення', 'Веб': 'Веб', 'Сцены': 'Сцени', 'Редактор': 'Редактор', 'Пользовательские': 'Користувацькі' },
    ru: { 'Все': 'Все', '★ Избранное': '★ Избранное', 'Живые': 'Живые', 'Обычные': 'Обычные', 'Шейдеры': 'Шейдеры', 'Аудио-реактивные': 'Аудио-реактивные', 'Интерактивные': 'Интерактивные', 'Виджеты': 'Виджеты', 'Видео': 'Видео', 'Изображения': 'Изображения', 'Веб': 'Веб', 'Сцены': 'Сцены', 'Редактор': 'Редактор', 'Пользовательские': 'Пользовательские' },
    en: { 'Все': 'All', '★ Избранное': '★ Favorites', 'Живые': 'Live', 'Обычные': 'Static', 'Шейдеры': 'Shaders', 'Аудио-реактивные': 'Audio-Reactive', 'Интерактивные': 'Interactive', 'Виджеты': 'Widgets', 'Видео': 'Videos', 'Изображения': 'Images', 'Веб': 'Web', 'Сцены': 'Scenes', 'Редактор': 'Editor', 'Пользовательские': 'Custom' },
    pl: { 'Все': 'Wszystkie', '★ Избранное': '★ Ulubione', 'Живые': 'Żywe', 'Обычные': 'Zwykłe', 'Шейдеры': 'Shadery', 'Аудио-реактивные': 'Audio-reaktywne', 'Интерактивные': 'Interaktywne', 'Виджеты': 'Widżety', 'Видео': 'Wideo', 'Изображения': 'Obrazy', 'Веб': 'Web', 'Сцены': 'Sceny', 'Редактор': 'Edytor', 'Пользовательские': 'Własne' },
    de: { 'Все': 'Alle', '★ Избранное': '★ Favoriten', 'Живые': 'Live', 'Обычные': 'Statisch', 'Шейдеры': 'Shader', 'Аудио-реактивные': 'Audio-Reaktiv', 'Интерактивные': 'Interaktiv', 'Виджеты': 'Widgets', 'Видео': 'Videos', 'Изображения': 'Bilder', 'Веб': 'Web', 'Сцены': 'Szenen', 'Редактор': 'Editor', 'Пользовательские': 'Eigene' },
    fr: { 'Все': 'Tous', '★ Избранное': '★ Favoris', 'Живые': 'Animés', 'Обычные': 'Statiques', 'Шейдеры': 'Shaders', 'Аудио-реактивные': 'Audio-réactif', 'Интерактивные': 'Interactif', 'Виджеты': 'Widgets', 'Видео': 'Vidéos', 'Изображения': 'Images', 'Веб': 'Web', 'Сцены': 'Scènes', 'Редактор': 'Éditeur', 'Пользовательские': 'Personnalisé' },
    es: { 'Все': 'Todos', '★ Избранное': '★ Favoritos', 'Живые': 'Animados', 'Обычные': 'Estáticos', 'Шейдеры': 'Shaders', 'Аудио-реактивные': 'Audio-reactivo', 'Интерактивные': 'Interactivo', 'Виджеты': 'Widgets', 'Видео': 'Videos', 'Изображения': 'Imágenes', 'Веб': 'Web', 'Сцены': 'Escenas', 'Редактор': 'Editor', 'Пользовательские': 'Propio' },
    it: { 'Все': 'Tutti', '★ Избранное': '★ Preferiti', 'Живые': 'Animati', 'Обычные': 'Statici', 'Шейдеры': 'Shader', 'Аудио-реактивные': 'Audio-reattivo', 'Интерактивные': 'Interattivo', 'Виджеты': 'Widget', 'Видео': 'Video', 'Изображения': 'Immagini', 'Веб': 'Web', 'Сцены': 'Scene', 'Редактор': 'Editor', 'Пользовательские': 'Personali' },
    ja: { 'Все': 'すべて', '★ Избранное': '★ お気に入り', 'Живые': 'ライブ', 'Обычные': '静止画', 'Шейдеры': 'シェーダー', 'Аудио-реактивные': 'オーディオ連動', 'Интерактивные': 'インタラクティブ', 'Виджеты': 'ウィジェット', 'Видео': '動画', 'Изображения': '画像', 'Веб': 'Web', 'Сцены': 'シーン', 'Редактор': 'エディタ', 'Пользовательские': 'カスタム' },
    ko: { 'Все': '전체', '★ Избранное': '★ 즐겨찾기', 'Живые': '라이브', 'Обычные': '일반', 'Шейдеры': '셰이더', 'Аудио-реактивные': '오디오 반응', 'Интерактивные': '인터랙티브', 'Виджеты': '위젯', 'Видео': '비디오', 'Изображения': '이미지', 'Веб': '웹', 'Сцены': '씬', 'Редактор': '에디터', 'Пользовательские': '사용자' }
  };

  function translateCategory(cat) {
    var code = (appState && appState.Settings && appState.Settings.Language) || 'ru';
    var map = I18N_CATS[code] || I18N_CATS.ru;
    return map[cat] || cat;
  }

  var I18N = {
    uk: {
      navTitle: 'НАВІГАЦІЯ', navLibrary: 'Бібліотека', navCatalog: 'Сайти шпалер', navClock: 'Годинник (HUD)', navDesktop: 'Робочий стіл OS',
      deskFencesTitle: 'Розумні контейнери (Fences) та Портали папок', fenceNamePh: 'Назва контейнера...', btnCreateFence: '+ Контейнер', btnCreatePortal: '+ Портал папки', btnQuickHide: '👁 Сховати / Показати (Ctrl+Alt+H)',
      fenceTplLbl: 'Швидкі шаблони:', tplApps: 'Програми', tplGames: 'Ігри', tplDocs: 'Документи', tplMedia: 'Медіа', tplDownloads: 'Завантаження (Портал)', autoSortTitle: 'Правила автосортування робочого столу',
      navConverter: 'Конвертер', convTitle: 'Офлайн-конвертер файлів',
      btnDonate: 'Підтримати проєкт', donateTitle: 'Підтримати розробку AuraWall', donateSub: 'AuraWall повністю безкоштовний і працює локально без реклами. Якщо програма вам подобається, ви можете добровільно пригостити автора кавою.', convScanBtn: '↻ Оновити рушії', convPickBtn: '+ Обрати файли', convDropTitle: 'Перетягніть файли сюди або натисніть для вибору', convDropSub: '100% локально на ПК · Від 1 до 100+ файлів · Автомаршрутизація A → B → C', convMergePdf: '📄 Зібрати в 1 PDF', convMergeZip: '📦 Упакувати в 1 ZIP', convTargetLbl: 'Оберіть цільовий формат', convOptsTitle: 'Параметри конвертації (якість, розмір, очищення)', convQualLbl: 'Якість', convMaxWLbl: 'Макс. ширина px (0 = оригінал)', convRotLbl: 'Поворот', convGrayLbl: 'Відтінки сірого (Ч/Б)', convFlipLbl: 'Віддзеркалити', convStripLbl: 'Очистити метадані', convDateLbl: 'Зберегти дату файлу', convTrashLbl: 'Оригінал у Кошик', convRunBtn: '⚡ Конвертувати', convQueueLbl: 'Черга обробки', convClearDone: 'Очистити готові', convEnginesTitle: 'Менеджер рушіїв (встановлення за вимогою)',
      ruleExtLbl: 'Розширення (.exe,.pdf,.png)', ruleKwLbl: 'Ключове слово у назві', ruleTargetLbl: 'Цільовий контейнер', btnAddSortRule: '+ Правило автосортування', btnRunAutoSort: '⚡ Відсортувати робочий стіл',
      dockTitle: 'Просунутий док (Fancy Dock) та Верхня панель', dockEnable: 'Увімкнути Fancy Dock (із фізикою збільшення)', topBarEnable: 'Увімкнути верхню статус-панель (Top Bar)',
      dockPosLbl: 'Позиція дока', posLeft: 'Зліва', posRight: 'Справа', dockVisLbl: 'Режим видимості', dockFloating: 'Плаваючий острів', dockAlways: 'Завжди поверх вікон', dockSmart: 'Розумне автоприховування', dockShowRunning: 'Показувати відкриті вікна', dockHideTaskbar: 'Приховати панель завдань Windows', dockReserveWorkArea: 'Резервувати робочу область (вікна не перекриваються)', dockAddApp: '+ Додати програму в док', dockSizeLbl: 'Розмір іконок дока', shellAccentLbl: 'Акцентний колір оболонки', dockOpLbl: 'Прозорість скла', dockRadLbl: 'Заокруглення кутів', dockGlowLbl: 'Сила світіння (Glow)', wgtSectionTitle: 'Скляні віджети робочого столу', wgtCalLbl: 'Міні-календар місяця', wgtWthLbl: 'Погода + CPU/RAM + Мережа', wgtMedLbl: 'Скляний медіа-плеєр', shellPresetsLbl: 'Швидкі теми:', dockMagLbl: 'Збільшення при наведенні',
      twmTitle: 'Тайлінговий менеджер вікон (TWM) та Пресети (.auradesk)', twmLayoutLbl: 'Сітка тайлінгу', twmGapLbl: 'Відступи (Gaps px)', btnTileNow: '⊞ Впорядкувати вікна (Ctrl+Alt+T)', btnSaveShell: '💾 Зберегти параметри оболонки', btnExportWs: '📤 Експорт .auradesk', btnImportWs: '📥 Імпорт .auradesk',
      brushHint: 'Намалюйте маску блюру (біле = розмито, гумка = у фокусі)', btnBrushPaint: '🖌 Блюр', btnBrushErase: '🧽 Фокус', btnBrushClear: 'Очистити',
      navEditor: 'Редактор сцен', navPlaylists: 'Плейлисти', navSettings: 'Налаштування', navUpdates: 'Що нового',
      updTabTitle: 'Що нового в AuraWall', updTabSub: 'Історія всіх оновлень, виправлень та нових функцій програми.',
      peekBtn: 'Перегляд', peekHint: 'ЧИСТИЙ ПЕРЕГЛЯД — ВІДПУСТІТЬ ДЛЯ ПОВЕРНЕННЯ UI', hintPeek: 'перегляд', hintCmd: 'команди',
      importBtn: '+ Імпорт', btnApply: 'Застосувати шпалери', btnReset: 'Скинути', btnSnapshot: 'Знімок', btnFile: 'Файл',
      btnAiUpscale: '✨ ШІ-апскейл', aiModelAnime: 'Аніме / Арт (ШІ)', aiModelPhoto: 'Фото / Реалізм (ШІ)', aiDlEngine: 'Завантаження ШІ-рушія', aiUpscaling: 'ШІ-апскейл...', aiDoneToast: 'Готово! Збережено:',
      btnDelete: 'Видалити з бібліотеки', lblSceneParams: 'ПАРАМЕТРИ СЦЕНИ', inspEmpty: 'Оберіть шпалери в каталозі для перегляду та налаштування', inspNoParams: 'У цих шпалер немає налаштовуваних параметрів.',
      sortDefault: 'За замовчуванням', sortCustom: 'Спочатку завантажені', sortFav: '★ Спочатку обрані', sortName: 'За назвою (А–Я)', sortNameDesc: 'За назвою (Я–А)', sortType: 'За категорією', sortSize: 'За розміром',
      siteMoe: 'Аніме, кіберпанк, 4K MP4 живі шпалери', siteMotion: 'Абстракції, ігри, неон, пейзажі в MP4', siteMylive: 'Велика колекція безкоштовних відео-шпалер',
      siteHut: 'Популярні HD/4K живі фони', sitePexels: 'Кінематографічні 4K-відео без водяних знаків', sitePixabay: 'Природа, космос, лупи та фонові відео',
      secPerf: 'Продуктивність та Автоматизація', lblFullscreen: 'При повноекранному додатку / грі',
      optFsPause: 'Ставити на паузу (економія GPU/CPU)', optFsMute: 'Тільки вимикати звук', optFsNone: 'Нічого не робити',
      lblFps: 'Обмеження FPS для шейдерів/сцен', lblPauseMax: 'Також ставити на паузу при розгорнутому вікні',
      lblPauseBattery: 'Автопауза від батареї (та при блокуванні екрана)',
      secAudio: 'Аудіо (WASAPI Loopback) та Монітори', lblAudioEnable: 'Захоплювати системний звук для аудіо-шпалер',
      lblAudioSens: 'Чутливість аудіо', lblSpanMonitors: 'Єдині шпалери (клонувати на всі монітори)',
      ambSoundLbl: 'Фоновий амбіент-звук (WebAudio)', ambOff: 'Вимкнено', ambRain: 'Мʼякий дощ (Rain)', ambBrown: 'Глибокий фокус (Brown Noise)', ambSpace: 'Космічний дрон (Deep Space)', ambVolLbl: 'Гучність амбіенту',
      secSystem: 'Система та Мова', lblLanguage: 'Мова інтерфейсу / Language', themeDynamic: '✦ Авто-колір під шпалери (Dynamic)',
      idleTitle: 'Скрінсейвер при простої (Idle Cinema)', idle3: 'Через 3 хвилини', idle5: 'Через 5 хвилин', idle10: 'Через 10 хвилин', idle15: 'Через 15 хвилин', idle30: 'Через 30 хвилин',
      lblAutostart: 'Запускати AuraWall автоматично разом із Windows', lblMinimized: 'Запускати згорнутим у системний трей',
      stabHibernate: 'UI Гібернація (0 MB у треї)', btnTrimRam: 'Стиснути ОЗП зараз', btnSaveSettings: 'Застосувати налаштування', btnExitApp: '⏻ Повністю вимкнути AuraWall',
      secUpdater: 'Оновлення програми', updHint: 'Натисніть «Перевірити оновлення» або оновіться в 1 клік.',
      lblUpdateSource: 'Папка проєкту (для локального оновлення)', lblUpdateUrl: 'URL маніфесту (update.json або GitHub Releases)',
      btnCheckUpd: 'Перевірити оновлення', btnLocalUpd: 'Оновити та перезапустити (1 клік)', btnRemoteUpd: 'Завантажити та встановити',
      catTitle: 'Встановлення шпалер із сайтів в 1 клік', catDesc: 'Відкрийте будь-який сайт у вбудованому браузері AuraWall і натисніть Download — файл автоматично встановиться на робочий стіл.', catOpenBtn: 'Відкрити сайт',
      wsSearchPh: 'Пошук живих шпалер по всіх сайтах (anime, cyberpunk, space, cars)...', wsSearchBtn: 'Пошук', wsAllSites: 'Усі сайти', wsTypeLive: 'Живі шпалери (Відео)', wsTypeStatic: 'Звичайні шпалери (Фото)', wsTypeAll: 'Усі разом', wsDownloadBtn: 'Завантажити', wsDownloading: 'Завантаження', wsInstalled: 'Встановлено', wsEmpty: 'Нічого не знайдено — спробуйте інший запит англійською (anime, space, neon).', wsQualAll: 'Якість: Авто (Макс)', wsQualEco: 'Eco / Lite (швидше)',
      clkTitle: 'Налаштування годинника поверх будь-яких шпалер', clkEnable: 'Увімкнути годинник поверх активних шпалер (відео, шейдери, фото)',
      clkStyleLbl: 'Стиль оформлення', clkStyleGlass: 'Скляна картка (Glass HUD)', clkStyleNeon: 'Неоновий кіберпанк', clkStyleMin: 'Мінімалізм (без рамки)', clkStylePoster: 'Великий постер (жирний)',
      clkFontLbl: 'Шрифт', clkPosLbl: 'Позиція на екрані', posCenter: 'По центру', posTopCenter: 'Зверху по центру', posBotCenter: 'Знизу по центру', posBotLeft: 'Знизу зліва', posBotRight: 'Знизу справа', posTopLeft: 'Зверху зліва', posTopRight: 'Зверху справа',
      clkSizeLbl: 'Розмір шрифту', clkGlowLbl: 'Сила світіння', opacityLbl: 'Прозорість', scaleLbl: 'Масштаб', clkTextColLbl: 'Колір цифр', clkGlowColLbl: 'Колір неонового світіння',
      clk24h: '24-годинний формат', clkSec: 'Показувати секунди', clkDate: 'Показувати дату', clkGlassBg: 'Скляна підкладка (Blur)', clkGreetToggle: 'Привітання / Підпис під годинником',
      clkGreetLbl: 'Свій текст під годинником (порожньо = авто-привітання)', clkGreetPh: 'Наприклад: WELCOME BACK або ваш нік...',
      visTitle: 'Універсальний аудіо-візуалізатор (WASAPI)', visEnable: 'Увімкнути аудіо-візуалізатор поверх будь-яких шпалер', visStyleLbl: 'Стиль візуалізатора',
      visBars: 'Дзеркальні стовпчики (знизу)', visWave: 'Неонова хвиля (знизу)', visRing: 'Орбітальне кільце (по центру)', visHeightLbl: 'Висота амплітуди', visColorLbl: 'Колір візуалізатора',
      curTitle: 'Інтерактивний шлейф курсора (поверх шпалер)', curEffectLbl: 'Ефект курсора на робочому столі', curNone: 'Вимкнено', curSparks: 'Крижані іскри (Sparks)', curComet: 'Неонова комета (Comet Trail)', curRipples: 'Водна брижа (Ripples)', curClickwave: 'Ударна хвиля кліку (Click Shockwave)', curColorLbl: 'Колір шлейфу курсора',
      sysHudTitle: 'Системний HUD-монітор (CPU / RAM поверх шпалер)', sysHudEnable: 'Показувати скляний віджет CPU та ОЗП на робочому столі', sysHudPosLbl: 'Позиція системного HUD',
      dimTitle: 'Розумне затемнення та захист очей (Night Dimmer)', dimStrengthLbl: 'Затемнення будь-яких шпалер', dimAutoNight: 'Авто-затемнення вночі (22:00 – 07:00)', dimWarmFilter: 'Теплий нічний фільтр (Eye Care)',
      npTitle: 'Зараз грає (Now Playing + Керування треками)', npSrcDefault: 'МЕДІА-ПЛЕЄР', npNoTrack: 'Немає активного треку (запустіть Spotify / YouTube Music)', npEnable: 'Показувати віджет «Зараз грає» на робочому столі', npShowEq: 'Живий міні-еквалайзер', npShowSrc: 'Показувати джерело (Spotify / YT)',
      npPosLbl: 'Позиція віджета музики', npStyleGlass: 'Скляна картка (Glass)', npStyleNeon: 'Неоновий контур (Neon)', npStylePill: 'Компактна капсула (Pill)',
      textColLbl: 'Колір тексту', accentColLbl: 'Колір акценту / рамки', freeXLbl: 'Вільна позиція X', freeYLbl: 'Вільна позиція Y', autoVal: 'Авто',
      npDragHint: 'Порада: ви можете затиснути віджет мишкою прямо на робочому столі та перетягнути його куди завгодно, а кнопки ⏮ ⏯ ⏭ працюють прямо на віджеті!',
      wthTitle: 'Жива погода на робочому столі (Weather HUD)', wthEnable: 'Показувати живу погоду на робочому столі', wthShowDet: 'Вітер і вологість (у стилі «Картка»)', wthRefreshBtn: 'Оновити погоду',
      wthCityLbl: 'Місто (порожньо = автовизначення)', wthCityPh: 'Наприклад: Київ, Варшава, Берлін...', wthPosLbl: 'Позиція віджета погоди', wthStyleLbl: 'Стиль віджета погоди', wthStylePill: 'Скляна капсула (Pill)', wthStyleCard: 'Картка з вітром і вологістю', wthUnitLbl: 'Одиниці температури', wthUnitC: 'Цельсій (°C)', wthUnitF: 'Фаренгейт (°F)',
      edTitlePh: 'Назва сцени...', edNewTpl: 'Новий шаблон (Canvas + Аудіо)', edPreviewBtn: 'Перегляд', edCodeBtn: 'Код', edSaveBtn: 'Зберегти і застосувати',
      plTitle: 'Автоматичне слайд-шоу (Плейлист)', plEnable: 'Увімкнути автозміну шпалер за таймером', plNameLbl: 'Назва плейлиста', plIntervalLbl: 'Інтервал зміни', plShuffleLbl: 'Випадковий порядок', plItemsLbl: 'Шпалери у плейлисті', plSaveBtn: 'Зберегти плейлист',
      dnTitle: 'День / Ніч — Автозміна за часом доби', dnEnable: 'Автоматично змінювати шпалери вранці та ввечері', dnDayLbl: 'Денні шпалери (з години)', dnNightLbl: 'Нічні шпалери (з години)', dnSaveBtn: 'Зберегти розклад День/Ніч',
      appRuleTitle: 'Розумні правила для програм (Per-App Rules)', appRuleDesc: 'Коли ви відкриваєте вказану програму (spotify, code, discord), AuraWall автоматично ставить обрані шпалери, а потім повертає попередні.', appRuleProcLbl: 'Імʼя процесу (без .exe)', appRuleProcPh: 'spotify, code, discord...', appRuleWpLbl: 'Шпалери для цієї програми', appRuleAddBtn: '+ Додати правило',
      profTitle: 'Швидкі профілі в 1 клік', profGamingSub: 'Автопауза в іграх · 30 FPS · 0% навантаження', profFocusSub: 'Скляний годинник · 30 FPS · Мʼякий перехід', profCinemaSub: '60 FPS · Кінематографічний вхід · Чистий екран', profPartySub: '60 FPS · WASAPI Візуалізатор · Іскри курсора',
      ctxApply: 'Застосувати шпалери', ctxFav: 'Обране', ctxRename: 'Перейменувати', ctxReset: 'Скинути параметри', ctxReveal: 'Показати у Провіднику', ctxDelete: 'Видалити',
      dropTitle: 'Відпустіть файли для імпорту', urlModalTitle: 'Додати веб-сторінку як шпалери', urlNameLbl: 'Назва', urlAddrLbl: 'URL адреса', btnCancel: 'Скасувати', btnAdd: 'Додати',
      statusActive: 'Рушій активний', maintToolsTitle: 'Обслуговування, резервні копії та Pro-інструменти', btnReattach: 'Переприв’язати шар', devUpdTitle: 'Розширені шляхи оновлень (Dev)', libEmpty: 'За вашим запитом шпалер не знайдено', libResetFilter: 'Скинути фільтри',
      cmdPh: 'Пошук шпалер або команди (пауза, 60 fps, годинник, знімок)...', changelogTitle: 'AuraWall Studio — Що нового', btnOk: 'Чудово',
      searchPh: 'Пошук шпалер, шейдерів, відео...', statusActive: 'Движок активний', statusPaused: 'На паузі', allMonitors: 'Усі монітори',
      lblUiTheme: 'Єдина тема акценту', lblTransition: 'Анімація появи шпалер',
      optTrCin: '✦ Кінематографічна', optTrIris: '◎ Радіальне розкриття', optTrSweep: '➔ Світлова хвиля', optTrFade: '◌ Мʼяке розчинення', optTrNone: '✕ Без анімації',
      lblGlobalHotkeys: 'Глобальні гарячі клавіші: Ctrl+Alt+P пауза · M звук · N далі · R випадкові',
      btnExportBackup: 'Експорт копії', btnImportBackup: 'Відновити', btnImportFolder: 'Імпорт папки',
      btnPruneMissing: 'Прибрати биті', btnClearCache: 'Очистити кеш', btnShortcuts: 'Створити ярлики', btnOpenDataDir: 'Папка даних',
      lblAutoUpdate: 'Автоматично завантажувати та встановлювати оновлення з GitHub при запуску',
      toastTheme: 'Тему оновлено', toastTransition: 'Анімацію переходу оновлено',
      toastSaved: 'Мову та налаштування застосовано', toastApplied: 'Шпалери застосовано'
    },
    ru: {
      navTitle: 'НАВИГАЦИЯ', navLibrary: 'Библиотека', navCatalog: 'Сайты обоев', navClock: 'Часы (HUD)', navDesktop: 'Рабочий стол OS',
      deskFencesTitle: 'Умные контейнеры (Fences) и Порталы папок', fenceNamePh: 'Название контейнера...', btnCreateFence: '+ Контейнер', btnCreatePortal: '+ Портал папки', btnQuickHide: '👁 Скрыть / Показать (Ctrl+Alt+H)',
      fenceTplLbl: 'Быстрые шаблоны:', tplApps: 'Программы', tplGames: 'Игры', tplDocs: 'Документы', tplMedia: 'Медиа', tplDownloads: 'Загрузки (Портал)', autoSortTitle: 'Правила автосортировки рабочего стола',
      navConverter: 'Конвертер', convTitle: 'Офлайн-конвертер файлов',
      btnDonate: 'Поддержать проект', donateTitle: 'Поддержать разработку AuraWall', donateSub: 'AuraWall полностью бесплатен и работает локально без рекламы и подписок. Если программа вам нравится, вы можете добровольно угостить автора кофе.', convScanBtn: '↻ Обновить движки', convPickBtn: '+ Выбрать файлы', convDropTitle: 'Перетащите файлы сюда или нажмите для выбора', convDropSub: '100% локально на вашем ПК · От 1 до 100+ файлов · Автомаршрутизация A → B → C', convMergePdf: '📄 Собрать в 1 PDF', convMergeZip: '📦 Упаковать в 1 ZIP', convTargetLbl: 'Выберите целевой формат', convOptsTitle: 'Параметры конвертации (качество, размер, очистка)', convQualLbl: 'Качество', convMaxWLbl: 'Макс. ширина px (0 = оригинал)', convRotLbl: 'Поворот', convGrayLbl: 'Оттенки серого (Ч/Б)', convFlipLbl: 'Отзеркалить', convStripLbl: 'Очистить метаданные', convDateLbl: 'Сохранить дату файла', convTrashLbl: 'Оригинал в Корзину', convRunBtn: '⚡ Конвертировать', convQueueLbl: 'Очередь обработки', convClearDone: 'Очистить готовые', convEnginesTitle: 'Менеджер движков (установка по требованию)',
      ruleExtLbl: 'Расширения (.exe,.pdf,.png)', ruleKwLbl: 'Ключевое слово в названии', ruleTargetLbl: 'Целевой контейнер', btnAddSortRule: '+ Правило автосортировки', btnRunAutoSort: '⚡ Отсортировать рабочий стол',
      dockTitle: 'Продвинутый док (Fancy Dock) и Верхняя панель', dockEnable: 'Включить Fancy Dock (с физикой увеличения)', topBarEnable: 'Включить верхнюю статус-панель (Top Bar)',
      dockPosLbl: 'Позиция дока', posLeft: 'Слева', posRight: 'Справа', dockVisLbl: 'Режим видимости', dockFloating: 'Плавающий остров', dockAlways: 'Всегда поверх окон', dockSmart: 'Умное автоскрытие', dockShowRunning: 'Показывать открытые окна', dockHideTaskbar: 'Скрыть панель задач Windows', dockReserveWorkArea: 'Резервировать рабочую область (окна не перекрываются)', dockAddApp: '+ Добавить приложение в док', dockSizeLbl: 'Размер иконок дока', shellAccentLbl: 'Акцентный цвет оболочки', dockOpLbl: 'Прозрачность стекла', dockRadLbl: 'Скругление углов', dockGlowLbl: 'Сила свечения (Glow)', wgtSectionTitle: 'Стеклянные виджеты рабочего стола', wgtCalLbl: 'Мини-календарь месяца', wgtWthLbl: 'Погода + CPU/RAM + Сеть', wgtMedLbl: 'Стеклянный медиа-плеер', shellPresetsLbl: 'Быстрые темы:', dockMagLbl: 'Увеличение при наведении',
      twmTitle: 'Тайлинговый менеджер окон и Пресеты (.auradesk)', twmLayoutLbl: 'Сетка тайлинга', twmGapLbl: 'Отступы (Gaps px)', btnTileNow: '⊞ Упорядочить окна (Ctrl+Alt+T)', btnSaveShell: '💾 Сохранить параметры оболочки', btnExportWs: '📤 Экспорт .auradesk', btnImportWs: '📥 Импорт .auradesk',
      brushHint: 'Нарисуйте маску блюра (белое = размыто, ластик = в фокусе)', btnBrushPaint: '🖌 Блюр', btnBrushErase: '🧽 Фокус', btnBrushClear: 'Очистить',
      navEditor: 'Редактор сцен', navPlaylists: 'Плейлисты', navSettings: 'Настройки', navUpdates: 'Что нового',
      updTabTitle: 'Что нового в AuraWall', updTabSub: 'История всех обновлений, исправлений и новых функций приложения.',
      peekBtn: 'Просмотр', peekHint: 'ЧИСТЫЙ ПРОСМОТР — ОТПУСТИТЕ ДЛЯ ВОЗВРАТА UI', hintPeek: 'просмотр', hintCmd: 'команды',
      importBtn: '+ Импорт', btnApply: 'Применить обои', btnReset: 'Сброс', btnSnapshot: 'Снимок', btnFile: 'Файл',
      btnAiUpscale: '✨ ИИ-апскейл', aiModelAnime: 'Аниме / Арт (ИИ)', aiModelPhoto: 'Фото / Реализм (ИИ)', aiDlEngine: 'Загрузка ИИ-движка', aiUpscaling: 'ИИ-апскейл...', aiDoneToast: 'Готово! Сохранено:',
      btnDelete: 'Удалить из библиотеки', lblSceneParams: 'ПАРАМЕТРЫ СЦЕНЫ', inspEmpty: 'Выберите обои в каталоге для предпросмотра и тонкой настройки', inspNoParams: 'У этих обоев нет настраиваемых параметров.',
      sortDefault: 'По умолчанию', sortCustom: 'Сначала скачанные', sortFav: '★ Сначала избранные', sortName: 'По названию (А–Я)', sortNameDesc: 'По названию (Я–А)', sortType: 'По категории', sortSize: 'По размеру',
      siteMoe: 'Аниме, киберпанк, 4K MP4 живые обои', siteMotion: 'Абстракции, игры, неон, пейзажи в MP4', siteMylive: 'Огромная коллекция бесплатных видео-обоев',
      siteHut: 'Популярные HD/4K живые фоны', sitePexels: 'Кинематографичные 4K-видео без водяных знаков', sitePixabay: 'Природа, космос, лупы и фоновые видео',
      secPerf: 'Производительность и Автоматизация', lblFullscreen: 'При полноэкранном приложении / игре',
      optFsPause: 'Ставить на паузу (экономия GPU/CPU)', optFsMute: 'Только отключать звук', optFsNone: 'Ничего не делать',
      lblFps: 'Ограничение FPS для шейдеров/сцен', lblPauseMax: 'Также ставить на паузу при развёрнутом окне',
      lblPauseBattery: 'Автопауза от батареи (и при блокировке экрана)',
      secAudio: 'Аудио (WASAPI Loopback) и Мониторы', lblAudioEnable: 'Захватывать системный звук для аудио-обоев',
      lblAudioSens: 'Чувствительность аудио', lblSpanMonitors: 'Единые обои (клонировать на все мониторы)',
      ambSoundLbl: 'Фоновый амбиент-звук (WebAudio)', ambOff: 'Выключен', ambRain: 'Мягкий дождь (Rain)', ambBrown: 'Глубокий фокус (Brown Noise)', ambSpace: 'Космический дрон (Deep Space)', ambVolLbl: 'Громкость амбиента',
      secSystem: 'Система и Язык', lblLanguage: 'Язык интерфейса / Language', themeDynamic: '✦ Авто-цвет под обои (Dynamic)',
      idleTitle: 'Скринсейвер при простое (Idle Cinema)', idle3: 'Через 3 минуты', idle5: 'Через 5 минут', idle10: 'Через 10 минут', idle15: 'Через 15 минут', idle30: 'Через 30 минут',
      lblAutostart: 'Запускать AuraWall автоматически вместе с Windows', lblMinimized: 'Запускать свёрнутым в системный трей',
      stabHibernate: 'UI Гибернация (0 MB в трее)', btnTrimRam: 'Сжать ОЗУ сейчас', btnSaveSettings: 'Применить настройки', btnExitApp: '⏻ Полностью выключить AuraWall',
      secUpdater: 'Обновление приложения', updHint: 'Нажмите «Проверить обновления» или обновите в 1 клик.',
      lblUpdateSource: 'Папка проекта (для локального обновления)', lblUpdateUrl: 'URL манифеста (update.json или GitHub Releases)',
      btnCheckUpd: 'Проверить обновления', btnLocalUpd: 'Обновить и перезапустить (1 клик)', btnRemoteUpd: 'Скачать и установить',
      catTitle: 'Установка обоев с сайтов в 1 клик', catDesc: 'Откройте любой сайт во встроенном браузере AuraWall и нажмите Download — файл автоматически установится на рабочий стол.', catOpenBtn: 'Открыть сайт',
      wsSearchPh: 'Поиск живых обоев по всем сайтам (anime, cyberpunk, space, cars)...', wsSearchBtn: 'Поиск', wsAllSites: 'Все сайты', wsTypeLive: 'Живые обои (Видео)', wsTypeStatic: 'Обычные обои (Фото)', wsTypeAll: 'Все вместе', wsDownloadBtn: 'Скачать', wsDownloading: 'Скачивание', wsInstalled: 'Установлено', wsEmpty: 'Ничего не найдено — попробуйте другой запрос на английском (anime, space, neon).', wsQualAll: 'Качество: Авто (Макс)', wsQualEco: 'Eco / Lite (быстрее)',
      clkTitle: 'Настройка часов поверх любых обоев', clkEnable: 'Включить часы поверх активных обоев (видео, шейдеры, фото)',
      clkStyleLbl: 'Стиль оформления', clkStyleGlass: 'Стеклянная карточка (Glass HUD)', clkStyleNeon: 'Неоновый киберпанк', clkStyleMin: 'Минимализм (без рамки)', clkStylePoster: 'Крупный постер (жирный)',
      clkFontLbl: 'Шрифт', clkPosLbl: 'Позиция на экране', posCenter: 'По центру', posTopCenter: 'Сверху по центру', posBotCenter: 'Снизу по центру', posBotLeft: 'Снизу слева', posBotRight: 'Снизу справа', posTopLeft: 'Сверху слева', posTopRight: 'Сверху справа',
      clkSizeLbl: 'Размер шрифта', clkGlowLbl: 'Сила свечения', opacityLbl: 'Прозрачность', scaleLbl: 'Масштаб', clkTextColLbl: 'Цвет цифр', clkGlowColLbl: 'Цвет неонового свечения',
      clk24h: '24-часовой формат', clkSec: 'Показывать секунды', clkDate: 'Показывать дату', clkGlassBg: 'Стеклянная подложка (Blur)', clkGreetToggle: 'Приветствие / Подпись под часами',
      clkGreetLbl: 'Свой текст под часами (оставьте пустым для авто-приветствия)', clkGreetPh: 'Например: WELCOME BACK или ваш ник...',
      visTitle: 'Универсальный аудио-визуализатор (WASAPI)', visEnable: 'Включить аудио-визуализатор поверх любых обоев', visStyleLbl: 'Стиль визуализатора',
      visBars: 'Зеркальные столбики (снизу)', visWave: 'Неоновая волна (снизу)', visRing: 'Орбитальное кольцо (по центру)', visHeightLbl: 'Высота амплитуды', visColorLbl: 'Цвет визуализатора',
      curTitle: 'Интерактивный шлейф курсора (поверх любых обоев)', curEffectLbl: 'Эффект курсора на рабочем столе', curNone: 'Выключено', curSparks: 'Ледяные искры (Sparks)', curComet: 'Неоновая комета (Comet Trail)', curRipples: 'Водная рябь (Ripples)', curClickwave: 'Ударная волна клика (Click Shockwave)', curColorLbl: 'Цвет шлейфа курсора',
      sysHudTitle: 'Системный HUD-монитор (CPU / RAM поверх обоев)', sysHudEnable: 'Показывать стеклянный виджет загрузки CPU и ОЗУ на рабочем столе', sysHudPosLbl: 'Позиция системного HUD',
      dimTitle: 'Умное затемнение и защита глаз (Night Dimmer)', dimStrengthLbl: 'Затемнение любых обоев', dimAutoNight: 'Авто-затемнение ночью (22:00 – 07:00)', dimWarmFilter: 'Тёплый ночной фильтр (Eye Care)',
      npTitle: 'Сейчас играет (Now Playing + Управление треками)', npSrcDefault: 'МЕДИА-ПЛЕЕР', npNoTrack: 'Нет активного трека (запустите Spotify / YouTube Music)', npEnable: 'Показывать виджет «Сейчас играет» на рабочем столе', npShowEq: 'Живой мини-эквалайзер', npShowSrc: 'Показывать источник (Spotify / YT)',
      npPosLbl: 'Позиция виджета музыки', npStyleGlass: 'Стеклянная карточка (Glass)', npStyleNeon: 'Неоновый контур (Neon)', npStylePill: 'Компактная капсула (Pill)',
      textColLbl: 'Цвет текста', accentColLbl: 'Цвет акцента / рамки', freeXLbl: 'Свободная позиция X', freeYLbl: 'Свободная позиция Y', autoVal: 'Авто',
      npDragHint: 'Совет: вы также можете просто зажать виджет мышкой прямо на рабочем столе и перетащить его куда угодно, а кнопки ⏮ ⏯ ⏭ работают прямо на виджете!',
      wthTitle: 'Живая погода на рабочем столе (Weather HUD)', wthEnable: 'Показывать живую погоду на рабочем столе', wthShowDet: 'Ветер и влажность (в стиле «Карточка»)', wthRefreshBtn: 'Обновить погоду',
      wthCityLbl: 'Город (пусто = автоопределение)', wthCityPh: 'Например: Киев, Варшава, Берлин...', wthPosLbl: 'Позиция виджета погоды', wthStyleLbl: 'Стиль виджета погоды', wthStylePill: 'Стеклянная капсула (Pill)', wthStyleCard: 'Карточка с ветром и влажностью', wthUnitLbl: 'Единицы температуры', wthUnitC: 'Цельсий (°C)', wthUnitF: 'Фаренгейт (°F)',
      edTitlePh: 'Название сцены...', edNewTpl: 'Новый шаблон (Canvas + Аудио)', edPreviewBtn: 'Предпросмотр', edCodeBtn: 'Код', edSaveBtn: 'Сохранить и применить',
      plTitle: 'Автоматическое слайд-шоу (Плейлист)', plEnable: 'Включить автосмену обоев по таймеру', plNameLbl: 'Название плейлиста', plIntervalLbl: 'Интервал смены', plShuffleLbl: 'Случайный порядок', plItemsLbl: 'Обои в плейлисте', plSaveBtn: 'Сохранить плейлист',
      dnTitle: 'День / Ночь — Автосмена по времени суток', dnEnable: 'Автоматически менять обои утром и вечером', dnDayLbl: 'Дневные обои (с часа)', dnNightLbl: 'Ночные обои (с часа)', dnSaveBtn: 'Сохранить расписание День/Ночь',
      appRuleTitle: 'Умные правила под приложения (Per-App Rules)', appRuleDesc: 'Когда вы открываете указанное приложение (spotify, code, discord), AuraWall автоматически ставит выбранные обои, а после переключения возвращает прежние.', appRuleProcLbl: 'Имя процесса (без .exe)', appRuleProcPh: 'spotify, code, discord...', appRuleWpLbl: 'Обои для этого приложения', appRuleAddBtn: '+ Добавить правило',
      profTitle: 'Быстрые профили в 1 клик', profGamingSub: 'Автопауза в играх · 30 FPS · 0% нагрузки', profFocusSub: 'Стеклянные часы · 30 FPS · Мягкий переход', profCinemaSub: '60 FPS · Кинематографичный вход · Чистый экран', profPartySub: '60 FPS · WASAPI Визуализатор · Искры курсора',
      ctxApply: 'Применить обои', ctxFav: 'Избранное', ctxRename: 'Переименовать', ctxReset: 'Сбросить параметры', ctxReveal: 'Показать в Проводнике', ctxDelete: 'Удалить',
      dropTitle: 'Отпустите файлы для импорта', urlModalTitle: 'Добавить веб-страницу как обои', urlNameLbl: 'Название', urlAddrLbl: 'URL адрес', btnCancel: 'Отмена', btnAdd: 'Добавить',
      statusActive: 'Движок активен', maintToolsTitle: 'Обслуживание, резервные копии и инструменты Pro', btnReattach: 'Перепривязать слой', devUpdTitle: 'Расширенные пути обновлений (Dev)', libEmpty: 'По вашему запросу обоев не найдено', libResetFilter: 'Сбросить фильтры',
      cmdPh: 'Поиск обоев или команды (пауза, 60 fps, часы, снимок)...', changelogTitle: 'AuraWall Studio — Что нового', btnOk: 'Отлично',
      searchPh: 'Поиск обоев, шейдеров, видео...', statusActive: 'Движок активен', statusPaused: 'На паузе', allMonitors: 'Все мониторы',
      lblUiTheme: 'Единая тема акцента', lblTransition: 'Анимация появления обоев',
      optTrCin: '✦ Кинематографичная', optTrIris: '◎ Радиальное раскрытие', optTrSweep: '➔ Световая волна', optTrFade: '◌ Мягкое растворение', optTrNone: '✕ Без анимации',
      lblGlobalHotkeys: 'Глобальные горячие клавиши: Ctrl+Alt+P пауза · M звук · N далее · R случайные',
      btnExportBackup: 'Экспорт копии', btnImportBackup: 'Восстановить', btnImportFolder: 'Импорт папки',
      btnPruneMissing: 'Убрать битые', btnClearCache: 'Очистить кэш', btnShortcuts: 'Создать ярлыки', btnOpenDataDir: 'Папка данных',
      lblAutoUpdate: 'Автоматически скачивать и устанавливать обновления с GitHub при запуске',
      toastTheme: 'Тема обновлена', toastTransition: 'Анимация перехода обновлена',
      toastSaved: 'Настройки применены', toastApplied: 'Обои применены'
    },
    en: {
      navTitle: 'NAVIGATION', navLibrary: 'Library', navCatalog: 'Wallpaper Sites', navClock: 'Clock (HUD)', navDesktop: 'Desktop OS',
      deskFencesTitle: 'Smart Containers (Fences) & Folder Portals', fenceNamePh: 'Container name...', btnCreateFence: '+ Container', btnCreatePortal: '+ Folder Portal', btnQuickHide: '👁 Quick Hide (Ctrl+Alt+H)',
      fenceTplLbl: 'Quick Templates:', tplApps: 'Apps', tplGames: 'Games', tplDocs: 'Documents', tplMedia: 'Media', tplDownloads: 'Downloads (Portal)', autoSortTitle: 'Desktop Auto-Sort Rules',
      navConverter: 'Converter', convTitle: 'Offline File Converter',
      btnDonate: 'Support Project', donateTitle: 'Support AuraWall Development', donateSub: 'AuraWall is 100% free, local, and ad-free. If you enjoy using it, you can voluntarily buy the developer a coffee.', convScanBtn: '↻ Scan Engines', convPickBtn: '+ Pick Files', convDropTitle: 'Drop files here or click to browse', convDropSub: '100% local & offline · 1 to 100+ files · Automatic A → B → C routing', convMergePdf: '📄 Merge to 1 PDF', convMergeZip: '📦 Pack to 1 ZIP', convTargetLbl: 'Choose target format', convOptsTitle: 'Conversion options (quality, resize, metadata)', convQualLbl: 'Quality', convMaxWLbl: 'Max width px (0 = original)', convRotLbl: 'Rotate', convGrayLbl: 'Grayscale (B&W)', convFlipLbl: 'Flip Horizontal', convStripLbl: 'Strip Metadata', convDateLbl: 'Preserve Date', convTrashLbl: 'Move Original to Trash', convRunBtn: '⚡ Convert Now', convQueueLbl: 'Processing Queue', convClearDone: 'Clear Completed', convEnginesTitle: 'On-Demand Engine Manager',
      ruleExtLbl: 'Extensions (.exe,.pdf,.png)', ruleKwLbl: 'Title keyword', ruleTargetLbl: 'Target container', btnAddSortRule: '+ Auto-Sort Rule', btnRunAutoSort: '⚡ Sort Desktop Now',
      dockTitle: 'Fancy Dock & Top Status Bar', dockEnable: 'Enable Fancy Dock (Mac-style magnification)', topBarEnable: 'Enable Top Status Bar (Waybar-style)',
      dockPosLbl: 'Dock Position', posLeft: 'Left', posRight: 'Right', dockVisLbl: 'Visibility Mode', dockFloating: 'Floating Island', dockAlways: 'Always on Top', dockSmart: 'Smart Auto-Hide', dockShowRunning: 'Show running windows', dockHideTaskbar: 'Hide Windows Taskbar', dockReserveWorkArea: 'Reserve work area (prevent window overlap)', dockAddApp: '+ Add App to Dock', dockSizeLbl: 'Dock Icon Size', shellAccentLbl: 'Shell Accent Color', dockOpLbl: 'Glass Opacity', dockRadLbl: 'Corner Radius', dockGlowLbl: 'Outer Glow Intensity', wgtSectionTitle: 'Glass Desktop Widgets', wgtCalLbl: 'Month Calendar Widget', wgtWthLbl: 'Weather + CPU/RAM + Net', wgtMedLbl: 'Glass Media Player Card', shellPresetsLbl: 'Quick Themes:', dockMagLbl: 'Hover Magnification',
      twmTitle: 'Tiling Window Manager (TWM) & Presets (.auradesk)', twmLayoutLbl: 'Tiling Layout', twmGapLbl: 'Window Gaps (px)', btnTileNow: '⊞ Tile Windows (Ctrl+Alt+T)', btnSaveShell: '💾 Save Shell Settings', btnExportWs: '📤 Export .auradesk', btnImportWs: '📥 Import .auradesk',
      brushHint: 'Paint blur mask (white = blurred, eraser = sharp focus)', btnBrushPaint: '🖌 Blur', btnBrushErase: '🧽 Focus', btnBrushClear: 'Clear',
      navEditor: 'Scene Editor', navPlaylists: 'Playlists', navSettings: 'Settings', navUpdates: 'What\'s New',
      updTabTitle: 'What\'s New in AuraWall', updTabSub: 'Full history of updates, bug fixes, and new features.',
      peekBtn: 'Peek', peekHint: 'CLEAN PREVIEW — RELEASE TO RESTORE UI', hintPeek: 'peek', hintCmd: 'commands',
      importBtn: '+ Import', btnApply: 'Apply Wallpaper', btnReset: 'Reset', btnSnapshot: 'Snapshot', btnFile: 'File',
      btnAiUpscale: '✨ AI Upscale', aiModelAnime: 'Anime / Art (AI)', aiModelPhoto: 'Photo / Realism (AI)', aiDlEngine: 'Downloading AI Engine', aiUpscaling: 'AI Upscaling...', aiDoneToast: 'Saved:',
      btnDelete: 'Remove from Library', lblSceneParams: 'SCENE PARAMETERS', inspEmpty: 'Select a wallpaper in the library to preview and customize', inspNoParams: 'This wallpaper has no customizable parameters.',
      sortDefault: 'Default', sortCustom: 'Downloaded First', sortFav: '★ Favorites first', sortName: 'By Name (A–Z)', sortNameDesc: 'By Name (Z–A)', sortType: 'By Category', sortSize: 'By File Size',
      siteMoe: 'Anime, cyberpunk, 4K MP4 live wallpapers', siteMotion: 'Abstract, gaming, neon, landscapes in MP4', siteMylive: 'Huge collection of free video wallpapers',
      siteHut: 'Popular HD/4K animated backgrounds', sitePexels: 'Cinematic 4K videos without watermarks', sitePixabay: 'Nature, space, loops and background videos',
      secPerf: 'Performance & Automation', lblFullscreen: 'When fullscreen app / game runs',
      optFsPause: 'Pause wallpaper (save GPU/CPU)', optFsMute: 'Mute audio only', optFsNone: 'Keep running',
      lblFps: 'FPS Limit for shaders/scenes', lblPauseMax: 'Also pause when a window is maximized',
      lblPauseBattery: 'Auto-pause on battery power (and screen lock)',
      secAudio: 'Audio (WASAPI Loopback) & Displays', lblAudioEnable: 'Capture system audio for reactive wallpapers',
      lblAudioSens: 'Audio Sensitivity', lblSpanMonitors: 'Clone same wallpaper to all monitors',
      ambSoundLbl: 'Ambient Focus Sound (WebAudio)', ambOff: 'Off', ambRain: 'Soft Rain', ambBrown: 'Deep Focus (Brown Noise)', ambSpace: 'Deep Space Drone', ambVolLbl: 'Ambient Volume',
      secSystem: 'System & Language', lblLanguage: 'Interface Language', themeDynamic: '✦ Auto-Match Wallpaper (Dynamic)',
      idleTitle: 'Idle Screensaver (Idle Cinema)', idle3: 'After 3 minutes', idle5: 'After 5 minutes', idle10: 'After 10 minutes', idle15: 'After 15 minutes', idle30: 'After 30 minutes',
      lblAutostart: 'Start AuraWall automatically with Windows', lblMinimized: 'Start minimized to system tray',
      stabHibernate: 'UI Hibernation (0 MB in tray)', btnTrimRam: 'Trim RAM now', btnSaveSettings: 'Apply Settings', btnExitApp: '⏻ Quit AuraWall Completely',
      secUpdater: 'App Updates', updHint: 'Click Check Updates or update in 1 click.',
      lblUpdateSource: 'Project folder (1-click local update)', lblUpdateUrl: 'Manifest URL (update.json or GitHub Releases)',
      btnCheckUpd: 'Check Updates', btnLocalUpd: 'Update & Restart (1 click)', btnRemoteUpd: 'Download & Install',
      catTitle: 'Install Wallpapers from Websites in 1 Click', catDesc: 'Open any site in AuraWall browser and click Download — the file auto-installs onto your desktop.', catOpenBtn: 'Open Site',
      wsSearchPh: 'Search live wallpapers across all sites (anime, cyberpunk, space, cars)...', wsSearchBtn: 'Search', wsAllSites: 'All Sites', wsTypeLive: 'Live Wallpapers (Video)', wsTypeStatic: 'Static Wallpapers (Photo)', wsTypeAll: 'All Together', wsDownloadBtn: 'Download', wsDownloading: 'Downloading', wsInstalled: 'Installed', wsEmpty: 'No wallpapers found — try another keyword (anime, space, neon).', wsQualAll: 'Quality: Auto (Max)', wsQualEco: 'Eco / Lite (Faster)',
      clkTitle: 'Global Clock Overlay Studio', clkEnable: 'Enable clock overlay on top of any wallpaper',
      clkStyleLbl: 'Visual Style', clkStyleGlass: 'Glass Card (Glass HUD)', clkStyleNeon: 'Neon Cyberpunk', clkStyleMin: 'Minimal (frameless)', clkStylePoster: 'Bold Poster',
      clkFontLbl: 'Font', clkPosLbl: 'Screen Position', posCenter: 'Center', posTopCenter: 'Top Center', posBotCenter: 'Bottom Center', posBotLeft: 'Bottom Left', posBotRight: 'Bottom Right', posTopLeft: 'Top Left', posTopRight: 'Top Right',
      clkSizeLbl: 'Font Size', clkGlowLbl: 'Glow Strength', opacityLbl: 'Opacity', scaleLbl: 'Scale', clkTextColLbl: 'Digit Color', clkGlowColLbl: 'Neon Glow Color',
      clk24h: '24-hour format', clkSec: 'Show seconds', clkDate: 'Show date', clkGlassBg: 'Glass backdrop (Blur)', clkGreetToggle: 'Greeting / Caption under clock',
      clkGreetLbl: 'Custom caption (leave empty for time-of-day greeting)', clkGreetPh: 'e.g. WELCOME BACK or your nickname...',
      visTitle: 'Universal Audio Visualizer (WASAPI)', visEnable: 'Enable audio visualizer over any wallpaper', visStyleLbl: 'Visualizer Style',
      visBars: 'Mirrored Bars (bottom)', visWave: 'Neon Wave (bottom)', visRing: 'Orbital Ring (center)', visHeightLbl: 'Amplitude Height', visColorLbl: 'Visualizer Color',
      curTitle: 'Interactive Cursor Trail (over any wallpaper)', curEffectLbl: 'Desktop Cursor Effect', curNone: 'Disabled', curSparks: 'Ice Sparks', curComet: 'Neon Comet Trail', curRipples: 'Water Ripples', curClickwave: 'Click Shockwave', curColorLbl: 'Cursor Trail Color',
      sysHudTitle: 'System HUD Monitor (CPU / RAM over wallpaper)', sysHudEnable: 'Show glass CPU & RAM widget on desktop', sysHudPosLbl: 'System HUD Position',
      dimTitle: 'Smart Dimmer & Eye Care (Night Dimmer)', dimStrengthLbl: 'Dim any wallpaper', dimAutoNight: 'Auto-dim at night (22:00 – 07:00)', dimWarmFilter: 'Warm night filter (Eye Care)',
      npTitle: 'Now Playing (+ Track Controls)', npSrcDefault: 'MEDIA PLAYER', npNoTrack: 'No active track (launch Spotify / YouTube Music)', npEnable: 'Show Now Playing widget on desktop', npShowEq: 'Live mini equalizer', npShowSrc: 'Show source (Spotify / YT)',
      npPosLbl: 'Music Widget Position', npStyleGlass: 'Glass Card', npStyleNeon: 'Neon Outline', npStylePill: 'Compact Pill',
      textColLbl: 'Text Color', accentColLbl: 'Accent / Border Color', freeXLbl: 'Free Position X', freeYLbl: 'Free Position Y', autoVal: 'Auto',
      npDragHint: 'Tip: drag the widget directly on your desktop to move it anywhere, and click ⏮ ⏯ ⏭ right on the widget to switch tracks!',
      wthTitle: 'Live Desktop Weather (Weather HUD)', wthEnable: 'Show live weather on desktop', wthShowDet: 'Wind & humidity (Card style)', wthRefreshBtn: 'Refresh Weather',
      wthCityLbl: 'City (empty = auto-detect)', wthCityPh: 'e.g. London, Kyiv, Berlin...', wthPosLbl: 'Weather Widget Position', wthStyleLbl: 'Weather Widget Style', wthStylePill: 'Glass Pill', wthStyleCard: 'Card with wind & humidity', wthUnitLbl: 'Temperature Unit', wthUnitC: 'Celsius (°C)', wthUnitF: 'Fahrenheit (°F)',
      edTitlePh: 'Scene name...', edNewTpl: 'New Template (Canvas + Audio)', edPreviewBtn: 'Preview', edCodeBtn: 'Code', edSaveBtn: 'Save & Apply',
      plTitle: 'Automatic Slideshow (Playlist)', plEnable: 'Enable timed wallpaper switching', plNameLbl: 'Playlist Name', plIntervalLbl: 'Switch Interval', plShuffleLbl: 'Shuffle order', plItemsLbl: 'Wallpapers in playlist', plSaveBtn: 'Save Playlist',
      dnTitle: 'Day / Night — Time-of-Day Switching', dnEnable: 'Automatically switch wallpaper morning & evening', dnDayLbl: 'Day wallpaper (from hour)', dnNightLbl: 'Night wallpaper (from hour)', dnSaveBtn: 'Save Day/Night Schedule',
      appRuleTitle: 'Per-App Smart Rules', appRuleDesc: 'When you focus a specific app (spotify, code, discord), AuraWall switches to its wallpaper and restores the previous one afterwards.', appRuleProcLbl: 'Process name (without .exe)', appRuleProcPh: 'spotify, code, discord...', appRuleWpLbl: 'Wallpaper for this app', appRuleAddBtn: '+ Add Rule',
      profTitle: '1-Click Quick Profiles', profGamingSub: 'Auto-pause in games · 30 FPS · 0% load', profFocusSub: 'Glass clock · 30 FPS · Soft fade', profCinemaSub: '60 FPS · Cinematic entrance · Clean screen', profPartySub: '60 FPS · WASAPI Visualizer · Cursor sparks',
      ctxApply: 'Apply Wallpaper', ctxFav: 'Favorite', ctxRename: 'Rename', ctxReset: 'Reset Parameters', ctxReveal: 'Show in Explorer', ctxDelete: 'Delete',
      dropTitle: 'Drop files to import', urlModalTitle: 'Add web page as wallpaper', urlNameLbl: 'Title', urlAddrLbl: 'URL Address', btnCancel: 'Cancel', btnAdd: 'Add',
      statusActive: 'Engine active', maintToolsTitle: 'Maintenance, Backups & Pro Tools', btnReattach: 'Reattach Layer', devUpdTitle: 'Advanced Update Paths (Dev)', libEmpty: 'No wallpapers match your filter', libResetFilter: 'Reset filters',
      cmdPh: 'Search wallpapers or commands (pause, 60 fps, clock, snapshot)...', changelogTitle: 'AuraWall Studio — What\'s New', btnOk: 'Great',
      searchPh: 'Search wallpapers, shaders, videos...', statusActive: 'Engine Active', statusPaused: 'Paused', allMonitors: 'All Monitors',
      lblUiTheme: 'Accent Theme', lblTransition: 'Wallpaper Entrance Animation',
      optTrCin: '✦ Cinematic (Blur + Beam)', optTrIris: '◎ Radial Iris Pulse', optTrSweep: '➔ Glacial Light Sweep', optTrFade: '◌ Smooth Fade', optTrNone: '✕ None (Instant)',
      lblGlobalHotkeys: 'Global Hotkeys: Ctrl+Alt+P pause · M mute · N next · R random',
      btnExportBackup: 'Export Backup', btnImportBackup: 'Restore', btnImportFolder: 'Import Folder',
      btnPruneMissing: 'Prune Missing', btnClearCache: 'Clear Cache', btnShortcuts: 'Create Shortcuts', btnOpenDataDir: 'Data Folder',
      lblAutoUpdate: 'Automatically download & install GitHub updates on startup',
      toastTheme: 'Theme updated', toastTransition: 'Transition animation updated',
      toastSaved: 'Settings applied', toastApplied: 'Wallpaper applied'
    },
    pl: {
      navTitle: 'NAWIGACJA', navLibrary: 'Biblioteka', navCatalog: 'Strony z tapetami', navClock: 'Zegar (HUD)', navDesktop: 'Pulpit OS',
      deskFencesTitle: 'Inteligentne kontenery (Fences) i Portale folderów', fenceNamePh: 'Nazwa kontenera...', btnCreateFence: '+ Kontener', btnCreatePortal: '+ Portal folderu', btnQuickHide: '👁 Ukryj / Pokaż (Ctrl+Alt+H)',
      fenceTplLbl: 'Szybkie szablony:', tplApps: 'Aplikacje', tplGames: 'Gry', tplDocs: 'Dokumenty', tplMedia: 'Media', tplDownloads: 'Pobrane (Portal)', autoSortTitle: 'Reguły autosortowania pulpitu',
      navConverter: 'Konwerter', convTitle: 'Konwerter plików offline', convScanBtn: '↻ Skanuj silniki', convPickBtn: '+ Wybierz pliki', convDropTitle: 'Upuść pliki tutaj lub kliknij, aby wybrać', convDropSub: '100% lokalnie · 1–100+ plików · Routing A → B → C', convMergePdf: '📄 Połącz w 1 PDF', convMergeZip: '📦 Spakuj w 1 ZIP', convTargetLbl: 'Wybierz format docelowy', convOptsTitle: 'Opcje konwersji', convQualLbl: 'Jakość', convMaxWLbl: 'Maks. szerokość px (0 = oryginał)', convRotLbl: 'Obrót', convGrayLbl: 'Skala szarości', convFlipLbl: 'Odbicie poziome', convStripLbl: 'Usuń metadane', convDateLbl: 'Zachowaj datę', convTrashLbl: 'Oryginał do Kosza', convRunBtn: '⚡ Konwertuj', convQueueLbl: 'Kolejka przetwarzania', convClearDone: 'Wyczyść gotowe', convEnginesTitle: 'Menedżer silników (On-Demand)',
      ruleExtLbl: 'Rozszerzenia (.exe,.pdf,.png)', ruleKwLbl: 'Słowo kluczowe', ruleTargetLbl: 'Docelowy kontener', btnAddSortRule: '+ Reguła sortowania', btnRunAutoSort: '⚡ Sortuj pulpit',
      dockTitle: 'Fancy Dock i Górny pasek stanu', dockEnable: 'Włącz Fancy Dock (efekt powiększenia)', topBarEnable: 'Włącz górny pasek stanu (Top Bar)',
      dockPosLbl: 'Pozycja doku', posLeft: 'Po lewej', posRight: 'Po prawej', dockVisLbl: 'Tryb widoczności', dockFloating: 'Pływająca wyspa', dockAlways: 'Zawsze na wierzchu', dockSmart: 'Inteligentne ukrywanie', dockShowRunning: 'Pokaż otwarte okna', dockHideTaskbar: 'Ukryj pasek zadań Windows', dockReserveWorkArea: 'Rezerwuj obszar roboczy (bez nakładania okien)', dockAddApp: '+ Dodaj aplikację do docka', dockSizeLbl: 'Rozmiar ikon doku', shellAccentLbl: 'Kolor akcentu powłoki', dockOpLbl: 'Przezroczystość szkła', dockRadLbl: 'Zaokrąglenie rogów', dockGlowLbl: 'Siła poświaty (Glow)', wgtSectionTitle: 'Szklane widżety pulpitu', wgtCalLbl: 'Mini-kalendarz miesiąca', wgtWthLbl: 'Pogoda + CPU/RAM + Sieć', wgtMedLbl: 'Szklany odtwarzacz mediów', shellPresetsLbl: 'Szybkie motywy:', dockMagLbl: 'Powiększenie po najechaniu',
      twmTitle: 'Kafelkowy menedżer okien (TWM) i Presety (.auradesk)', twmLayoutLbl: 'Układ kafelków', twmGapLbl: 'Odstępy (px)', btnTileNow: '⊞ Ułóż okna (Ctrl+Alt+T)', btnSaveShell: '💾 Zapisz ustawienia powłoki', btnExportWs: '📤 Eksport .auradesk', btnImportWs: '📥 Import .auradesk',
      brushHint: 'Namaluj maskę rozmycia (białe = rozmyte, gumka = ostrość)', btnBrushPaint: '🖌 Rozmycie', btnBrushErase: '🧽 Ostrość', btnBrushClear: 'Wyczyść',
      navEditor: 'Edytor scen', navPlaylists: 'Playlisty', navSettings: 'Ustawienia', navUpdates: 'Co nowego',
      updTabTitle: 'Co nowego w AuraWall', updTabSub: 'Historia wszystkich aktualizacji, poprawek i nowych funkcji.',
      peekBtn: 'Podgląd', peekHint: 'CZYSTY PODGLĄD — PUŚĆ, ABY WRÓCIĆ DO UI', hintPeek: 'podgląd', hintCmd: 'komendy',
      importBtn: '+ Importuj', btnApply: 'Zastosuj tapetę', btnReset: 'Resetuj', btnSnapshot: 'Zrzut', btnFile: 'Plik',
      btnAiUpscale: '✨ Skalowanie AI', aiModelAnime: 'Anime / Art (AI)', aiModelPhoto: 'Foto / Realizm (AI)', aiDlEngine: 'Pobieranie silnika AI', aiUpscaling: 'Skalowanie AI...', aiDoneToast: 'Zapisano:',
      btnDelete: 'Usuń z biblioteki', lblSceneParams: 'PARAMETRY SCENY', inspEmpty: 'Wybierz tapetę z katalogu, aby ją dostosować', inspNoParams: 'Ta tapeta nie ma konfigurowalnych parametrów.',
      sortDefault: 'Domyślnie', sortCustom: 'Najpierw pobrane', sortFav: '★ Najpierw ulubione', sortName: 'Wg nazwy (A–Z)', sortNameDesc: 'Wg nazwy (Z–A)', sortType: 'Wg kategorii', sortSize: 'Wg rozmiaru',
      siteMoe: 'Anime, cyberpunk, tapety 4K MP4', siteMotion: 'Abstrakcje, gry, neon, krajobrazy MP4', siteMylive: 'Ogromna kolekcja darmowych tapet wideo',
      siteHut: 'Popularne animowane tła HD/4K', sitePexels: 'Kinowe filmy 4K bez znaków wodnych', sitePixabay: 'Natura, kosmos i pętle wideo',
      secPerf: 'Wydajność i Automatyzacja', lblFullscreen: 'Gdy aplikacja / gra na pełnym ekranie',
      optFsPause: 'Wstrzymaj (oszczędność GPU/CPU)', optFsMute: 'Tylko wycisz dźwięk', optFsNone: 'Nic nie rób',
      lblFps: 'Limit FPS dla shaderów/scen', lblPauseMax: 'Wstrzymaj także przy zmaksymalizowanym oknie',
      lblPauseBattery: 'Autopauza na baterii i blokadzie ekranu',
      secAudio: 'Audio (WASAPI) i Monitory', lblAudioEnable: 'Przechwytuj dźwięk systemowy',
      lblAudioSens: 'Czułość audio', lblSpanMonitors: 'Klonuj tapetę na wszystkie monitory',
      ambSoundLbl: 'Dźwięk tła (WebAudio)', ambOff: 'Wyłączony', ambRain: 'Delikatny deszcz', ambBrown: 'Głęboki fokus (Brown Noise)', ambSpace: 'Kosmiczny dron', ambVolLbl: 'Głośność tła',
      secSystem: 'System i Język', lblLanguage: 'Język interfejsu', themeDynamic: '✦ Auto-kolor z tapety (Dynamic)',
      idleTitle: 'Wygaszacz bezczynności (Idle Cinema)', idle3: 'Po 3 minutach', idle5: 'Po 5 minutach', idle10: 'Po 10 minutach', idle15: 'Po 15 minutach', idle30: 'Po 30 minutach',
      lblAutostart: 'Uruchamiaj AuraWall z Windows', lblMinimized: 'Uruchamiaj w zasobniku',
      stabHibernate: 'Hibernacja UI (0 MB w zasobniku)', btnTrimRam: 'Zwolnij RAM', btnSaveSettings: 'Zastosuj ustawienia',
      secUpdater: 'Aktualizacje', updHint: 'Sprawdź aktualizacje lub zaktualizuj 1 kliknięciem.',
      lblUpdateSource: 'Folder projektu', lblUpdateUrl: 'URL manifestu',
      btnCheckUpd: 'Sprawdź aktualizacje', btnLocalUpd: 'Zaktualizuj i uruchom ponownie', btnRemoteUpd: 'Pobierz i zainstaluj',
      catTitle: 'Instalacja tapet ze stron w 1 kliknięciu', catDesc: 'Otwórz dowolną stronę w przeglądarce AuraWall i kliknij Download.', catOpenBtn: 'Otwórz stronę',
      wsSearchPh: 'Szukaj żywych tapet na wszystkich stronach (anime, cyberpunk, space)...', wsSearchBtn: 'Szukaj', wsAllSites: 'Wszystkie', wsTypeLive: 'Żywe tapety (Wideo)', wsTypeStatic: 'Zwykłe tapety (Zdjęcia)', wsTypeAll: 'Wszystkie razem', wsDownloadBtn: 'Pobierz', wsDownloading: 'Pobieranie', wsInstalled: 'Zainstalowano', wsEmpty: 'Nic nie znaleziono — spróbuj innego hasła (anime, space, neon).', wsQualAll: 'Jakość: Auto (Maks)', wsQualEco: 'Eco / Lite (szybciej)',
      clkTitle: 'Ustawienia zegara na tapecie', clkEnable: 'Włącz zegar na wszystkich tapetach',
      clkStyleLbl: 'Styl', clkStyleGlass: 'Szklana karta (Glass HUD)', clkStyleNeon: 'Neonowy cyberpunk', clkStyleMin: 'Minimalizm (bez ramki)', clkStylePoster: 'Duży plakat',
      clkFontLbl: 'Czcionka', clkPosLbl: 'Pozycja na ekranie', posCenter: 'Środek', posTopCenter: 'Góra środek', posBotCenter: 'Dół środek', posBotLeft: 'Dół lewo', posBotRight: 'Dół prawo', posTopLeft: 'Góra lewo', posTopRight: 'Góra prawo',
      clkSizeLbl: 'Rozmiar czcionki', clkGlowLbl: 'Siła blasku', opacityLbl: 'Przezroczystość', scaleLbl: 'Skala', clkTextColLbl: 'Kolor cyfr', clkGlowColLbl: 'Kolor blasku',
      clk24h: 'Format 24-godzinny', clkSec: 'Pokaż sekundy', clkDate: 'Pokaż datę', clkGlassBg: 'Szklane tło (Blur)', clkGreetToggle: 'Powitanie pod zegarem',
      clkGreetLbl: 'Własny tekst (puste = automatyczne powitanie)', clkGreetPh: 'np. WELCOME BACK lub twój nick...',
      visTitle: 'Uniwersalny wizualizator audio (WASAPI)', visEnable: 'Włącz wizualizator audio na każdej tapecie', visStyleLbl: 'Styl wizualizatora',
      visBars: 'Słupki lustrzane (dół)', visWave: 'Neonowa fala (dół)', visRing: 'Pierścień orbitalny (środek)', visHeightLbl: 'Wysokość amplitudy', visColorLbl: 'Kolor wizualizatora',
      curTitle: 'Interaktywny ślad kursora', curEffectLbl: 'Efekt kursora na pulpicie', curNone: 'Wyłączony', curSparks: 'Lodowe iskry', curComet: 'Neonowa kometa', curRipples: 'Fale wody', curClickwave: 'Fala kliknięcia', curColorLbl: 'Kolor śladu',
      sysHudTitle: 'Monitor systemowy HUD (CPU / RAM)', sysHudEnable: 'Pokaż widżet CPU i RAM na pulpicie', sysHudPosLbl: 'Pozycja HUD',
      dimTitle: 'Inteligentne przyciemnianie (Night Dimmer)', dimStrengthLbl: 'Przyciemnienie tapety', dimAutoNight: 'Auto-przyciemnianie w nocy (22:00 – 07:00)', dimWarmFilter: 'Ciepły filtr nocny (Eye Care)',
      npTitle: 'Teraz odtwarzane (Now Playing + Sterowanie)', npSrcDefault: 'ODTWARZACZ', npNoTrack: 'Brak aktywnego utworu (uruchom Spotify / YT Music)', npEnable: 'Pokaż widżet muzyki na pulpicie', npShowEq: 'Mini korektor na żywo', npShowSrc: 'Pokaż źródło (Spotify / YT)',
      npPosLbl: 'Pozycja widżetu muzyki', npStyleGlass: 'Szklana karta', npStyleNeon: 'Neonowy kontur', npStylePill: 'Kompaktowa kapsuła',
      textColLbl: 'Kolor tekstu', accentColLbl: 'Kolor akcentu / ramki', freeXLbl: 'Dowolna pozycja X', freeYLbl: 'Dowolna pozycja Y', autoVal: 'Auto',
      npDragHint: 'Wskazówka: możesz przeciągnąć widżet myszką bezpośrednio na pulpicie, a przyciski ⏮ ⏯ ⏭ działają prosto na widżecie!',
      wthTitle: 'Pogoda na żywo na pulpicie (Weather HUD)', wthEnable: 'Pokaż pogodę na pulpicie', wthShowDet: 'Wiatr i wilgotność (styl Karta)', wthRefreshBtn: 'Odśwież pogodę',
      wthCityLbl: 'Miasto (puste = auto)', wthCityPh: 'np. Warszawa, Kijów, Berlin...', wthPosLbl: 'Pozycja widżetu pogody', wthStyleLbl: 'Styl widżetu pogody', wthStylePill: 'Szklana kapsuła', wthStyleCard: 'Karta z wiatrem i wilgotnością', wthUnitLbl: 'Jednostka temperatury', wthUnitC: 'Celsjusz (°C)', wthUnitF: 'Fahrenheit (°F)',
      edTitlePh: 'Nazwa sceny...', edNewTpl: 'Nowy szablon (Canvas + Audio)', edPreviewBtn: 'Podgląd', edCodeBtn: 'Kod', edSaveBtn: 'Zapisz i zastosuj',
      plTitle: 'Automatyczny pokaz slajdów', plEnable: 'Włącz zmianę tapet wg czasu', plNameLbl: 'Nazwa playlisty', plIntervalLbl: 'Interwał', plShuffleLbl: 'Losowo', plItemsLbl: 'Tapety w playliście', plSaveBtn: 'Zapisz playlistę',
      dnTitle: 'Dzień / Noc — Zmiana wg pory dnia', dnEnable: 'Automatycznie zmieniaj tapetę rano i wieczorem', dnDayLbl: 'Tapeta dzienna (od godz.)', dnNightLbl: 'Tapeta nocna (od godz.)', dnSaveBtn: 'Zapisz harmonogram',
      appRuleTitle: 'Reguły dla aplikacji (Per-App Rules)', appRuleDesc: 'Gdy otworzysz wybraną aplikację (spotify, code, discord), AuraWall automatycznie przełączy tapetę.', appRuleProcLbl: 'Nazwa procesu (bez .exe)', appRuleProcPh: 'spotify, code, discord...', appRuleWpLbl: 'Tapeta dla aplikacji', appRuleAddBtn: '+ Dodaj regułę',
      profTitle: 'Szybkie profile w 1 kliknięciu', profGamingSub: 'Autopauza w grach · 30 FPS · 0% obciążenia', profFocusSub: 'Szklany zegar · 30 FPS · Miękkie przejście', profCinemaSub: '60 FPS · Kinowe wejście · Czysty ekran', profPartySub: '60 FPS · Wizualizator WASAPI · Iskry kursora',
      ctxApply: 'Zastosuj tapetę', ctxFav: 'Ulubione', ctxRename: 'Zmień nazwę', ctxReset: 'Resetuj parametry', ctxReveal: 'Pokaż w Eksploratorze', ctxDelete: 'Usuń',
      dropTitle: 'Upuść pliki, aby zaimportować', urlModalTitle: 'Dodaj stronę jako tapetę', urlNameLbl: 'Nazwa', urlAddrLbl: 'Adres URL', btnCancel: 'Anuluj', btnAdd: 'Dodaj',
      statusActive: 'Silnik aktywny', maintToolsTitle: 'Konserwacja, kopie zapasowe i narzędzia Pro', btnReattach: 'Przypnij warstwę ponownie', devUpdTitle: 'Zaawansowane ścieżki aktualizacji (Dev)', libEmpty: 'Brak tapet pasujących do filtra', libResetFilter: 'Resetuj filtry',
      cmdPh: 'Szukaj tapet lub komend (pauza, 60 fps, zegar)...', changelogTitle: 'AuraWall Studio — Co nowego', btnOk: 'Świetnie',
      searchPh: 'Szukaj tapet, shaderów, wideo...', statusActive: 'Silnik aktywny', statusPaused: 'Wstrzymano', allMonitors: 'Wszystkie monitory',
      lblUiTheme: 'Motyw akcentu', lblTransition: 'Animacja pojawiania tapety',
      optTrCin: '✦ Kinowa', optTrIris: '◎ Promieniste otwarcie', optTrSweep: '➔ Fala światła', optTrFade: '◌ Płynne zanikanie', optTrNone: '✕ Bez animacji',
      lblGlobalHotkeys: 'Globalne skróty: Ctrl+Alt+P pauza · M dźwięk · N dalej · R losowo',
      btnExportBackup: 'Eksport kopii', btnImportBackup: 'Przywróć', btnImportFolder: 'Importuj folder',
      btnPruneMissing: 'Usuń uszkodzone', btnClearCache: 'Wyczyść cache', btnShortcuts: 'Utwórz skróty', btnOpenDataDir: 'Folder danych',
      lblAutoUpdate: 'Automatycznie pobieraj i instaluj aktualizacje z GitHub przy starcie',
      toastTheme: 'Motyw zaktualizowany', toastTransition: 'Animacja przejścia zaktualizowana',
      toastSaved: 'Ustawienia zapisane', toastApplied: 'Tapeta zastosowana'
    },
    de: {
      navTitle: 'NAVIGATION', navLibrary: 'Bibliothek', navCatalog: 'Wallpaper-Seiten', navClock: 'Uhr (HUD)', navDesktop: 'Desktop OS',
      deskFencesTitle: 'Smarte Container (Fences) & Ordner-Portale', fenceNamePh: 'Containername...', btnCreateFence: '+ Container', btnCreatePortal: '+ Ordner-Portal', btnQuickHide: '👁 Ausblenden (Ctrl+Alt+H)',
      fenceTplLbl: 'Schnellvorlagen:', tplApps: 'Apps', tplGames: 'Spiele', tplDocs: 'Dokumente', tplMedia: 'Medien', tplDownloads: 'Downloads (Portal)', autoSortTitle: 'Desktop-Autosortierregeln',
      navConverter: 'Konverter', convTitle: 'Offline-Dateikonverter', convScanBtn: '↻ Engines prüfen', convPickBtn: '+ Dateien wählen', convDropTitle: 'Dateien hierher ziehen oder klicken', convDropSub: '100% lokal · 1–100+ Dateien · A → B → C Routing', convMergePdf: '📄 Zu 1 PDF vereinen', convMergeZip: '📦 In 1 ZIP packen', convTargetLbl: 'Zielformat wählen', convOptsTitle: 'Konvertierungsoptionen', convQualLbl: 'Qualität', convMaxWLbl: 'Max. Breite px (0 = Original)', convRotLbl: 'Drehen', convGrayLbl: 'Graustufen', convFlipLbl: 'Horizontal spiegeln', convStripLbl: 'Metadaten entfernen', convDateLbl: 'Datum behalten', convTrashLbl: 'Original in Papierkorb', convRunBtn: '⚡ Konvertieren', convQueueLbl: 'Warteschlange', convClearDone: 'Fertige leeren', convEnginesTitle: 'Engine-Manager (On-Demand)',
      ruleExtLbl: 'Erweiterungen (.exe,.pdf,.png)', ruleKwLbl: 'Schlüsselwort', ruleTargetLbl: 'Ziel-Container', btnAddSortRule: '+ Sortierregel', btnRunAutoSort: '⚡ Desktop sortieren',
      dockTitle: 'Fancy Dock & Obere Statusleiste', dockEnable: 'Fancy Dock aktivieren (Vergrößerungseffekt)', topBarEnable: 'Obere Statusleiste (Top Bar) aktivieren',
      dockPosLbl: 'Dock-Position', posLeft: 'Links', posRight: 'Rechts', dockVisLbl: 'Sichtbarkeit', dockFloating: 'Schwebende Insel', dockAlways: 'Immer im Vordergrund', dockSmart: 'Smart Auto-Hide', dockShowRunning: 'Geöffnete Fenster anzeigen', dockHideTaskbar: 'Windows-Taskleiste ausblenden', dockReserveWorkArea: 'Arbeitsbereich reservieren (Fenster nicht überdecken)', dockAddApp: '+ App zum Dock hinzufügen', dockSizeLbl: 'Dock-Symbolgröße', shellAccentLbl: 'Shell-Akzentfarbe', dockOpLbl: 'Glas-Deckkraft', dockRadLbl: 'Eckenradius', dockGlowLbl: 'Leuchtintensität (Glow)', wgtSectionTitle: 'Glas-Desktop-Widgets', wgtCalLbl: 'Monatskalender-Widget', wgtWthLbl: 'Wetter + CPU/RAM + Netz', wgtMedLbl: 'Glas-Mediaplayer-Karte', shellPresetsLbl: 'Schnell-Themes:', dockMagLbl: 'Vergrößerung',
      twmTitle: 'Tiling Window Manager (TWM) & Presets (.auradesk)', twmLayoutLbl: 'Tiling-Layout', twmGapLbl: 'Abstände (px)', btnTileNow: '⊞ Fenster anordnen (Ctrl+Alt+T)', btnSaveShell: '💾 Shell speichern', btnExportWs: '📤 Export .auradesk', btnImportWs: '📥 Import .auradesk',
      brushHint: 'Unschärfe-Maske malen (Weiß = unscharf, Radierer = scharf)', btnBrushPaint: '🖌 Unschärfe', btnBrushErase: '🧽 Fokus', btnBrushClear: 'Leeren',
      navEditor: 'Szenen-Editor', navPlaylists: 'Playlists', navSettings: 'Einstellungen', navUpdates: 'Neuigkeiten',
      updTabTitle: 'Neuigkeiten in AuraWall', updTabSub: 'Verlauf aller Updates, Fehlerbehebungen und neuen Funktionen.',
      peekBtn: 'Vorschau', peekHint: 'REINE VORSCHAU — LOSLASSEN FÜR UI', hintPeek: 'Vorschau', hintCmd: 'Befehle',
      importBtn: '+ Import', btnApply: 'Anwenden', btnReset: 'Zurücksetzen', btnSnapshot: 'Schnappschuss', btnFile: 'Datei',
      btnAiUpscale: '✨ KI-Upscale', aiModelAnime: 'Anime / Art (KI)', aiModelPhoto: 'Foto / Realismus (KI)', aiDlEngine: 'KI-Engine wird geladen', aiUpscaling: 'KI-Upscaling...', aiDoneToast: 'Gespeichert:',
      btnDelete: 'Entfernen', lblSceneParams: 'SZENEN-PARAMETER', inspEmpty: 'Wähle ein Wallpaper zum Anpassen aus', inspNoParams: 'Dieses Wallpaper hat keine anpassbaren Parameter.',
      sortDefault: 'Standard', sortCustom: 'Heruntergeladene zuerst', sortFav: '★ Favoriten zuerst', sortName: 'Nach Name (A–Z)', sortNameDesc: 'Nach Name (Z–A)', sortType: 'Nach Kategorie', sortSize: 'Nach Dateigröße',
      siteMoe: 'Anime, Cyberpunk, 4K MP4 Live-Wallpaper', siteMotion: 'Abstrakt, Gaming, Neon, Landschaften in MP4', siteMylive: 'Riesige Sammlung kostenloser Video-Wallpaper',
      siteHut: 'Beliebte HD/4K animierte Hintergründe', sitePexels: 'Kinoreife 4K-Videos ohne Wasserzeichen', sitePixabay: 'Natur, Weltraum und Video-Loops',
      secPerf: 'Leistung & Automatisierung', lblFullscreen: 'Bei Vollbild-App / Spiel',
      optFsPause: 'Pausieren (GPU/CPU sparen)', optFsMute: 'Nur stummschalten', optFsNone: 'Weiterlaufen',
      lblFps: 'FPS-Limit für Shader/Szenen', lblPauseMax: 'Auch bei maximiertem Fenster pausieren',
      lblPauseBattery: 'Autopause im Akkubetrieb & Sperrbildschirm',
      secAudio: 'Audio (WASAPI) & Monitore', lblAudioEnable: 'System-Audio für reaktive Wallpaper erfassen',
      lblAudioSens: 'Audio-Empfindlichkeit', lblSpanMonitors: 'Wallpaper auf alle Monitore klonen',
      ambSoundLbl: 'Hintergrund-Ambient (WebAudio)', ambOff: 'Aus', ambRain: 'Sanfter Regen', ambBrown: 'Tiefer Fokus (Brown Noise)', ambSpace: 'Weltraum-Drohne', ambVolLbl: 'Ambient-Lautstärke',
      secSystem: 'System & Sprache', lblLanguage: 'Sprache / Language', themeDynamic: '✦ Auto-Farbe aus Wallpaper (Dynamic)',
      idleTitle: 'Bildschirmschoner (Idle Cinema)', idle3: 'Nach 3 Minuten', idle5: 'Nach 5 Minuten', idle10: 'Nach 10 Minuten', idle15: 'Nach 15 Minuten', idle30: 'Nach 30 Minuten',
      lblAutostart: 'AuraWall mit Windows starten', lblMinimized: 'Minimiert im Tray starten',
      stabHibernate: 'UI-Ruhezustand (0 MB im Tray)', btnTrimRam: 'RAM jetzt leeren', btnSaveSettings: 'Einstellungen speichern',
      secUpdater: 'App-Updates', updHint: 'Nach Updates suchen oder per 1-Klick aktualisieren.',
      lblUpdateSource: 'Projektordner', lblUpdateUrl: 'Manifest-URL',
      btnCheckUpd: 'Nach Updates suchen', btnLocalUpd: 'Aktualisieren & Neustarten', btnRemoteUpd: 'Herunterladen',
      catTitle: 'Wallpaper direkt von Websites installieren', catDesc: 'Öffne eine Seite im AuraWall-Browser und klicke auf Download.', catOpenBtn: 'Seite öffnen',
      wsSearchPh: 'Live-Wallpaper auf allen Seiten suchen (anime, cyberpunk, space)...', wsSearchBtn: 'Suchen', wsAllSites: 'Alle Seiten', wsTypeLive: 'Live-Wallpaper (Video)', wsTypeStatic: 'Statische Wallpaper (Foto)', wsTypeAll: 'Alle zusammen', wsDownloadBtn: 'Laden', wsDownloading: 'Lädt', wsInstalled: 'Installiert', wsEmpty: 'Keine Treffer — probiere ein anderes Stichwort (anime, space, neon).', wsQualAll: 'Qualität: Auto (Max)', wsQualEco: 'Eco / Lite (schneller)',
      clkTitle: 'Uhr-Overlay Studio', clkEnable: 'Uhr über jedem Wallpaper anzeigen',
      clkStyleLbl: 'Stil', clkStyleGlass: 'Glaskarte (Glass HUD)', clkStyleNeon: 'Neon-Cyberpunk', clkStyleMin: 'Minimal (rahmenlos)', clkStylePoster: 'Großes Poster',
      clkFontLbl: 'Schriftart', clkPosLbl: 'Position', posCenter: 'Mitte', posTopCenter: 'Oben Mitte', posBotCenter: 'Unten Mitte', posBotLeft: 'Unten Links', posBotRight: 'Unten Rechts', posTopLeft: 'Oben Links', posTopRight: 'Oben Rechts',
      clkSizeLbl: 'Schriftgröße', clkGlowLbl: 'Leuchtstärke', opacityLbl: 'Deckkraft', scaleLbl: 'Skalierung', clkTextColLbl: 'Ziffernfarbe', clkGlowColLbl: 'Neonfarbe',
      clk24h: '24-Stunden-Format', clkSec: 'Sekunden anzeigen', clkDate: 'Datum anzeigen', clkGlassBg: 'Glashintergrund (Blur)', clkGreetToggle: 'Begrüßung unter der Uhr',
      clkGreetLbl: 'Eigener Text (leer = automatische Begrüßung)', clkGreetPh: 'z.B. WELCOME BACK oder dein Name...',
      visTitle: 'Universeller Audio-Visualizer (WASAPI)', visEnable: 'Audio-Visualizer über jedem Wallpaper aktivieren', visStyleLbl: 'Visualizer-Stil',
      visBars: 'Spiegelbalken (unten)', visWave: 'Neonwelle (unten)', visRing: 'Orbitalring (Mitte)', visHeightLbl: 'Amplitude', visColorLbl: 'Visualizer-Farbe',
      curTitle: 'Interaktive Mausspur (über jedem Wallpaper)', curEffectLbl: 'Desktop-Mauseffekt', curNone: 'Aus', curSparks: 'Eisfunken (Sparks)', curComet: 'Neonkomet (Comet)', curRipples: 'Wasserwellen', curClickwave: 'Klick-Schockwelle', curColorLbl: 'Spurfarbe',
      sysHudTitle: 'System-HUD Monitor (CPU / RAM)', sysHudEnable: 'Glas-Widget für CPU & RAM auf dem Desktop anzeigen', sysHudPosLbl: 'System-HUD Position',
      dimTitle: 'Smart Dimmer & Augenschutz (Night Dimmer)', dimStrengthLbl: 'Wallpaper abdunkeln', dimAutoNight: 'Nachts automatisch abdunkeln (22:00 – 07:00)', dimWarmFilter: 'Warmer Nachtfilter (Eye Care)',
      npTitle: 'Läuft gerade (Now Playing + Steuerung)', npSrcDefault: 'MEDIENPLAYER', npNoTrack: 'Kein aktiver Titel (starte Spotify / YT Music)', npEnable: 'Now-Playing-Widget auf dem Desktop anzeigen', npShowEq: 'Live Mini-Equalizer', npShowSrc: 'Quelle anzeigen (Spotify / YT)',
      npPosLbl: 'Position Musik-Widget', npStyleGlass: 'Glaskarte', npStyleNeon: 'Neon-Rahmen', npStylePill: 'Kompakte Kapsel',
      textColLbl: 'Textfarbe', accentColLbl: 'Akzent- / Rahmenfarbe', freeXLbl: 'Freie Position X', freeYLbl: 'Freie Position Y', autoVal: 'Auto',
      npDragHint: 'Tipp: Ziehe das Widget direkt auf dem Desktop an jede beliebige Stelle — ⏮ ⏯ ⏭ funktionieren direkt darauf!',
      wthTitle: 'Live-Wetter auf dem Desktop (Weather HUD)', wthEnable: 'Live-Wetter auf dem Desktop anzeigen', wthShowDet: 'Wind & Luftfeuchtigkeit (Karten-Stil)', wthRefreshBtn: 'Wetter aktualisieren',
      wthCityLbl: 'Stadt (leer = automatisch)', wthCityPh: 'z.B. Berlin, Wien, Zürich...', wthPosLbl: 'Position Wetter-Widget', wthStyleLbl: 'Wetter-Widget Stil', wthStylePill: 'Glaskapsel', wthStyleCard: 'Karte mit Wind & Feuchte', wthUnitLbl: 'Temperatureinheit', wthUnitC: 'Celsius (°C)', wthUnitF: 'Fahrenheit (°F)',
      edTitlePh: 'Szenenname...', edNewTpl: 'Neue Vorlage (Canvas + Audio)', edPreviewBtn: 'Vorschau', edCodeBtn: 'Code', edSaveBtn: 'Speichern & Anwenden',
      plTitle: 'Automatische Diashow', plEnable: 'Zeitgesteuerten Wechsel aktivieren', plNameLbl: 'Playlist-Name', plIntervalLbl: 'Intervall', plShuffleLbl: 'Zufällig', plItemsLbl: 'Wallpaper', plSaveBtn: 'Playlist speichern',
      dnTitle: 'Tag / Nacht — Automatischer Wechsel', dnEnable: 'Wallpaper morgens und abends automatisch wechseln', dnDayLbl: 'Tag-Wallpaper (ab Uhr)', dnNightLbl: 'Nacht-Wallpaper (ab Uhr)', dnSaveBtn: 'Tag/Nacht speichern',
      appRuleTitle: 'App-Regeln (Per-App Rules)', appRuleDesc: 'Beim Fokus einer App (spotify, code, discord) wechselt AuraWall automatisch das Wallpaper.', appRuleProcLbl: 'Prozessname (ohne .exe)', appRuleProcPh: 'spotify, code, discord...', appRuleWpLbl: 'Wallpaper für diese App', appRuleAddBtn: '+ Regel hinzufügen',
      profTitle: '1-Klick Schnellprofile', profGamingSub: 'Autopause in Spielen · 30 FPS · 0% Last', profFocusSub: 'Glasuhr · 30 FPS · Sanfter Übergang', profCinemaSub: '60 FPS · Kinostart · Freier Bildschirm', profPartySub: '60 FPS · WASAPI Visualizer · Mausfunken',
      ctxApply: 'Anwenden', ctxFav: 'Favorit', ctxRename: 'Umbenennen', ctxReset: 'Parameter zurücksetzen', ctxReveal: 'Im Explorer zeigen', ctxDelete: 'Löschen',
      dropTitle: 'Dateien zum Importieren ablegen', urlModalTitle: 'Webseite als Wallpaper hinzufügen', urlNameLbl: 'Titel', urlAddrLbl: 'URL-Adresse', btnCancel: 'Abbrechen', btnAdd: 'Hinzufügen',
      statusActive: 'Engine aktiv', maintToolsTitle: 'Wartung, Backups & Pro-Tools', btnReattach: 'Ebene neu verbinden', devUpdTitle: 'Erweiterte Update-Pfade (Dev)', libEmpty: 'Keine Wallpaper für diesen Filter gefunden', libResetFilter: 'Filter zurücksetzen',
      cmdPh: 'Wallpaper oder Befehl suchen (Pause, 60 fps, Uhr)...', changelogTitle: 'AuraWall Studio — Neuigkeiten', btnOk: 'Super',
      searchPh: 'Wallpaper, Shader, Videos suchen...', statusActive: 'Engine aktiv', statusPaused: 'Pausiert', allMonitors: 'Alle Monitore',
      lblUiTheme: 'Akzent-Theme', lblTransition: 'Wallpaper-Übergang',
      optTrCin: '✦ Kinematisch', optTrIris: '◎ Iris-Öffnung', optTrSweep: '➔ Lichtwelle', optTrFade: '◌ Sanftes Einblenden', optTrNone: '✕ Keine Animation',
      lblGlobalHotkeys: 'Globale Hotkeys: Ctrl+Alt+P Pause · M Ton · N Weiter · R Zufall',
      btnExportBackup: 'Backup exportieren', btnImportBackup: 'Wiederherstellen', btnImportFolder: 'Ordner importieren',
      btnPruneMissing: 'Defekte entfernen', btnClearCache: 'Cache leeren', btnShortcuts: 'Verknüpfungen', btnOpenDataDir: 'Datenordner',
      lblAutoUpdate: 'GitHub-Updates beim Start automatisch herunterladen & installieren',
      toastTheme: 'Theme aktualisiert', toastTransition: 'Übergangsanimation aktualisiert',
      toastSaved: 'Einstellungen gespeichert', toastApplied: 'Wallpaper angewendet'
    },
    fr: {
      navTitle: 'NAVIGATION', navLibrary: 'Bibliothèque', navCatalog: 'Sites de fonds', navClock: 'Horloge (HUD)', navDesktop: 'Bureau OS',
      deskFencesTitle: 'Conteneurs intelligents (Fences) & Portails', fenceNamePh: 'Nom du conteneur...', btnCreateFence: '+ Conteneur', btnCreatePortal: '+ Portail dossier', btnQuickHide: '👁 Masquer / Afficher (Ctrl+Alt+H)',
      fenceTplLbl: 'Modèles rapides :', tplApps: 'Apps', tplGames: 'Jeux', tplDocs: 'Documents', tplMedia: 'Médias', tplDownloads: 'Téléchargements (Portail)', autoSortTitle: 'Règles de tri automatique',
      navConverter: 'Convertisseur', convTitle: 'Convertisseur hors ligne', convScanBtn: '↻ Actualiser', convPickBtn: '+ Choisir fichiers', convDropTitle: 'Déposez vos fichiers ici ou cliquez', convDropSub: '100% local · 1 à 100+ fichiers · Routage A → B → C', convMergePdf: '📄 Fusionner en PDF', convMergeZip: '📦 Compresser en ZIP', convTargetLbl: 'Format cible', convOptsTitle: 'Options de conversion', convQualLbl: 'Qualité', convMaxWLbl: 'Largeur max px (0 = original)', convRotLbl: 'Rotation', convGrayLbl: 'Niveaux de gris', convFlipLbl: 'Miroir horizontal', convStripLbl: 'Supprimer métadonnées', convDateLbl: 'Conserver la date', convTrashLbl: 'Original vers Corbeille', convRunBtn: '⚡ Convertir', convQueueLbl: 'File d’attente', convClearDone: 'Effacer terminés', convEnginesTitle: 'Gestionnaire de moteurs (On-Demand)',
      ruleExtLbl: 'Extensions (.exe,.pdf,.png)', ruleKwLbl: 'Mot-clé', ruleTargetLbl: 'Conteneur cible', btnAddSortRule: '+ Règle de tri', btnRunAutoSort: '⚡ Trier le bureau',
      dockTitle: 'Fancy Dock & Barre supérieure', dockEnable: 'Activer Fancy Dock (grossissement Mac)', topBarEnable: 'Activer la barre d’état supérieure',
      dockPosLbl: 'Position du dock', posLeft: 'Gauche', posRight: 'Droite', dockVisLbl: 'Visibilité', dockFloating: 'Île flottante', dockAlways: 'Toujours visible', dockSmart: 'Masquage intelligent', dockShowRunning: 'Afficher les fenêtres ouvertes', dockHideTaskbar: 'Masquer la barre des tâches Windows', dockReserveWorkArea: 'Réserver la zone de travail (sans chevauchement)', dockAddApp: '+ Ajouter une app au Dock', dockSizeLbl: 'Taille des icônes', shellAccentLbl: 'Couleur d’accentuation', dockOpLbl: 'Opacité du verre', dockRadLbl: 'Rayon des coins', dockGlowLbl: 'Intensité de lueur (Glow)', wgtSectionTitle: 'Widgets verre du bureau', wgtCalLbl: 'Mini-calendrier mensuel', wgtWthLbl: 'Météo + CPU/RAM + Réseau', wgtMedLbl: 'Carte lecteur média verre', shellPresetsLbl: 'Thèmes rapides:', dockMagLbl: 'Grossissement',
      twmTitle: 'Gestionnaire de fenêtres (TWM) & Préréglages (.auradesk)', twmLayoutLbl: 'Disposition', twmGapLbl: 'Espacement (px)', btnTileNow: '⊞ Organiser (Ctrl+Alt+T)', btnSaveShell: '💾 Enregistrer', btnExportWs: '📤 Exporter .auradesk', btnImportWs: '📥 Importer .auradesk',
      brushHint: 'Peindre le masque (blanc = flou, gomme = netteté)', btnBrushPaint: '🖌 Flou', btnBrushErase: '🧽 Netteté', btnBrushClear: 'Effacer',
      navEditor: 'Éditeur', navPlaylists: 'Playlists', navSettings: 'Paramètres', navUpdates: 'Nouveautés',
      updTabTitle: 'Nouveautés dans AuraWall', updTabSub: 'Historique complet des mises à jour, correctifs et nouveautés.',
      peekBtn: 'Aperçu', peekHint: 'APERÇU PUR — RELÂCHEZ POUR AFFICHER L’UI', hintPeek: 'aperçu', hintCmd: 'commandes',
      importBtn: '+ Importer', btnApply: 'Appliquer', btnReset: 'Réinitialiser', btnSnapshot: 'Capture', btnFile: 'Fichier',
      btnAiUpscale: '✨ Upscale IA', aiModelAnime: 'Anime / Art (IA)', aiModelPhoto: 'Photo / Réalisme (IA)', aiDlEngine: 'Téléchargement IA', aiUpscaling: 'Upscale IA...', aiDoneToast: 'Enregistré :',
      btnDelete: 'Supprimer', lblSceneParams: 'PARAMÈTRES', inspEmpty: 'Sélectionnez un fond pour le prévisualiser et le personnaliser', inspNoParams: 'Ce fond n’a aucun paramètre personnalisable.',
      sortDefault: 'Par défaut', sortCustom: 'Téléchargés d’abord', sortFav: '★ Favoris d’abord', sortName: 'Par nom (A–Z)', sortNameDesc: 'Par nom (Z–A)', sortType: 'Par catégorie', sortSize: 'Par taille',
      siteMoe: 'Anime, cyberpunk, fonds 4K MP4', siteMotion: 'Abstrait, jeux, néon, paysages MP4', siteMylive: 'Vaste collection de fonds vidéo gratuits',
      siteHut: 'Fonds animés HD/4K populaires', sitePexels: 'Vidéos 4K cinématiques sans filigrane', sitePixabay: 'Nature, espace et boucles vidéo',
      secPerf: 'Performance & Automatisation', lblFullscreen: 'En plein écran / jeu',
      optFsPause: 'Mettre en pause (GPU/CPU)', optFsMute: 'Couper le son uniquement', optFsNone: 'Ne rien faire',
      lblFps: 'Limite FPS', lblPauseMax: 'Pause si une fenêtre est agrandie',
      lblPauseBattery: 'Pause sur batterie et écran verrouillé',
      secAudio: 'Audio (WASAPI) & Écrans', lblAudioEnable: 'Capturer le son système',
      lblAudioSens: 'Sensibilité audio', lblSpanMonitors: 'Cloner sur tous les écrans',
      ambSoundLbl: 'Son ambiant (WebAudio)', ambOff: 'Désactivé', ambRain: 'Pluie douce', ambBrown: 'Focus profond (Brown Noise)', ambSpace: 'Drone spatial', ambVolLbl: 'Volume ambiant',
      secSystem: 'Système & Langue', lblLanguage: 'Langue de l’interface', themeDynamic: '✦ Couleur auto du fond (Dynamic)',
      idleTitle: 'Économiseur (Idle Cinema)', idle3: 'Après 3 minutes', idle5: 'Après 5 minutes', idle10: 'Après 10 minutes', idle15: 'Après 15 minutes', idle30: 'Après 30 minutes',
      lblAutostart: 'Lancer avec Windows', lblMinimized: 'Démarrer réduit dans la barre',
      stabHibernate: 'Hibernation UI (0 Mo en barre)', btnTrimRam: 'Libérer RAM', btnSaveSettings: 'Enregistrer',
      secUpdater: 'Mises à jour', updHint: 'Vérifiez les mises à jour ou mettez à jour en 1 clic.',
      lblUpdateSource: 'Dossier projet', lblUpdateUrl: 'URL du manifeste',
      btnCheckUpd: 'Vérifier', btnLocalUpd: 'Mettre à jour & Redémarrer', btnRemoteUpd: 'Télécharger',
      catTitle: 'Installer des fonds depuis le web', catDesc: 'Ouvrez un site dans AuraWall et cliquez sur Download.', catOpenBtn: 'Ouvrir',
      wsSearchPh: 'Rechercher des fonds animés sur tous les sites (anime, space, cars)...', wsSearchBtn: 'Rechercher', wsAllSites: 'Tous les sites', wsTypeLive: 'Fonds animés (Vidéo)', wsTypeStatic: 'Fonds statiques (Photo)', wsTypeAll: 'Tous ensemble', wsDownloadBtn: 'Télécharger', wsDownloading: 'Téléchargement', wsInstalled: 'Installé', wsEmpty: 'Aucun résultat — essayez un autre mot-clé (anime, space, neon).', wsQualAll: 'Qualité : Auto (Max)', wsQualEco: 'Éco / Lite (rapide)',
      clkTitle: 'Studio Horloge', clkEnable: 'Afficher l’horloge sur tous les fonds',
      clkStyleLbl: 'Style', clkStyleGlass: 'Carte verre (Glass HUD)', clkStyleNeon: 'Néon cyberpunk', clkStyleMin: 'Minimal (sans cadre)', clkStylePoster: 'Affiche grasse',
      clkFontLbl: 'Police', clkPosLbl: 'Position', posCenter: 'Centre', posTopCenter: 'Haut centre', posBotCenter: 'Bas centre', posBotLeft: 'Bas gauche', posBotRight: 'Bas droite', posTopLeft: 'Haut gauche', posTopRight: 'Haut droite',
      clkSizeLbl: 'Taille police', clkGlowLbl: 'Lueur', opacityLbl: 'Opacité', scaleLbl: 'Échelle', clkTextColLbl: 'Couleur chiffres', clkGlowColLbl: 'Couleur néon',
      clk24h: 'Format 24h', clkSec: 'Afficher secondes', clkDate: 'Afficher date', clkGlassBg: 'Fond verre (Flou)', clkGreetToggle: 'Message sous l’horloge',
      clkGreetLbl: 'Texte personnalisé (vide = salutation auto)', clkGreetPh: 'ex. WELCOME BACK ou votre pseudo...',
      visTitle: 'Visualiseur audio universel (WASAPI)', visEnable: 'Activer le visualiseur audio sur tous les fonds', visStyleLbl: 'Style du visualiseur',
      visBars: 'Barres miroir (bas)', visWave: 'Onde néon (bas)', visRing: 'Anneau orbital (centre)', visHeightLbl: 'Amplitude', visColorLbl: 'Couleur',
      curTitle: 'Traînée de curseur interactive', curEffectLbl: 'Effet du curseur sur le bureau', curNone: 'Désactivé', curSparks: 'Étincelles glacées', curComet: 'Comète néon', curRipples: 'Ondes d’eau', curClickwave: 'Onde de clic', curColorLbl: 'Couleur traînée',
      sysHudTitle: 'Moniteur HUD Système (CPU / RAM)', sysHudEnable: 'Afficher le widget CPU et RAM sur le bureau', sysHudPosLbl: 'Position HUD Système',
      dimTitle: 'Assombrissement nocturne (Night Dimmer)', dimStrengthLbl: 'Assombrir le fond', dimAutoNight: 'Auto-assombrir la nuit (22:00 – 07:00)', dimWarmFilter: 'Filtre chaud (Eye Care)',
      npTitle: 'En cours (Now Playing + Contrôles)', npSrcDefault: 'LECTEUR MÉDIA', npNoTrack: 'Aucune piste active (lancez Spotify / YT Music)', npEnable: 'Afficher le widget musique sur le bureau', npShowEq: 'Mini égaliseur', npShowSrc: 'Afficher la source (Spotify / YT)',
      npPosLbl: 'Position widget musique', npStyleGlass: 'Carte verre', npStyleNeon: 'Contour néon', npStylePill: 'Pilule compacte',
      textColLbl: 'Couleur du texte', accentColLbl: 'Couleur accent / bordure', freeXLbl: 'Position libre X', freeYLbl: 'Position libre Y', autoVal: 'Auto',
      npDragHint: 'Astuce : faites glisser le widget directement sur le bureau et utilisez ⏮ ⏯ ⏭ dessus !',
      wthTitle: 'Météo en direct sur le bureau (Weather HUD)', wthEnable: 'Afficher la météo sur le bureau', wthShowDet: 'Vent et humidité (style Carte)', wthRefreshBtn: 'Actualiser météo',
      wthCityLbl: 'Ville (vide = détection auto)', wthCityPh: 'ex. Paris, Lyon, Bruxelles...', wthPosLbl: 'Position widget météo', wthStyleLbl: 'Style widget météo', wthStylePill: 'Pilule verre', wthStyleCard: 'Carte avec vent & humidité', wthUnitLbl: 'Unité température', wthUnitC: 'Celsius (°C)', wthUnitF: 'Fahrenheit (°F)',
      edTitlePh: 'Nom de la scène...', edNewTpl: 'Nouveau modèle (Canvas + Audio)', edPreviewBtn: 'Aperçu', edCodeBtn: 'Code', edSaveBtn: 'Enregistrer & Appliquer',
      plTitle: 'Diaporama automatique', plEnable: 'Activer le changement automatique', plNameLbl: 'Nom', plIntervalLbl: 'Intervalle', plShuffleLbl: 'Aléatoire', plItemsLbl: 'Fonds inclus', plSaveBtn: 'Enregistrer',
      dnTitle: 'Jour / Nuit — Changement automatique', dnEnable: 'Changer le fond automatiquement matin et soir', dnDayLbl: 'Fond de jour (dès h)', dnNightLbl: 'Fond de nuit (dès h)', dnSaveBtn: 'Enregistrer Jour/Nuit',
      appRuleTitle: 'Règles par application (Per-App Rules)', appRuleDesc: 'Lorsque vous ouvrez une app (spotify, code, discord), AuraWall applique son fond dédié.', appRuleProcLbl: 'Nom du processus (sans .exe)', appRuleProcPh: 'spotify, code, discord...', appRuleWpLbl: 'Fond pour cette app', appRuleAddBtn: '+ Ajouter une règle',
      profTitle: 'Profils rapides en 1 clic', profGamingSub: 'Pause auto en jeu · 30 FPS · 0% charge', profFocusSub: 'Horloge verre · 30 FPS · Fondu doux', profCinemaSub: '60 FPS · Entrée cinéma · Écran épuré', profPartySub: '60 FPS · Visualiseur WASAPI · Étincelles',
      ctxApply: 'Appliquer', ctxFav: 'Favori', ctxRename: 'Renommer', ctxReset: 'Réinitialiser', ctxReveal: 'Afficher dans l’Explorateur', ctxDelete: 'Supprimer',
      dropTitle: 'Déposez vos fichiers pour importer', urlModalTitle: 'Ajouter une page web comme fond', urlNameLbl: 'Titre', urlAddrLbl: 'Adresse URL', btnCancel: 'Annuler', btnAdd: 'Ajouter',
      statusActive: 'Moteur actif', maintToolsTitle: 'Maintenance, sauvegardes et outils Pro', btnReattach: 'Rattacher la couche', devUpdTitle: 'Chemins de mise à jour avancés (Dev)', libEmpty: 'Aucun fond ne correspond à votre filtre', libResetFilter: 'Réinitialiser les filtres',
      cmdPh: 'Rechercher un fond ou une commande (pause, 60 fps)...', changelogTitle: 'AuraWall Studio — Nouveautés', btnOk: 'Parfait',
      searchPh: 'Rechercher...', statusActive: 'Moteur actif', statusPaused: 'En pause', allMonitors: 'Tous les écrans',
      lblUiTheme: 'Thème d’accent', lblTransition: 'Animation d’apparition',
      optTrCin: '✦ Cinématique', optTrIris: '◎ Ouverture radiale', optTrSweep: '➔ Onde lumineuse', optTrFade: '◌ Fondu doux', optTrNone: '✕ Sans animation',
      lblGlobalHotkeys: 'Raccourcis globaux : Ctrl+Alt+P pause · M son · N suivant · R aléatoire',
      btnExportBackup: 'Exporter', btnImportBackup: 'Restaurer', btnImportFolder: 'Importer dossier',
      btnPruneMissing: 'Nettoyer', btnClearCache: 'Vider le cache', btnShortcuts: 'Créer raccourcis', btnOpenDataDir: 'Dossier données',
      lblAutoUpdate: 'Télécharger et installer automatiquement les mises à jour GitHub',
      toastTheme: 'Thème mis à jour', toastTransition: 'Animation mise à jour',
      toastSaved: 'Paramètres enregistrés', toastApplied: 'Fond appliqué'
    },
    es: {
      navTitle: 'NAVEGACIÓN', navLibrary: 'Biblioteca', navCatalog: 'Sitios web', navClock: 'Reloj (HUD)', navDesktop: 'Escritorio OS',
      deskFencesTitle: 'Contenedores inteligentes (Fences) y Portales', fenceNamePh: 'Nombre del contenedor...', btnCreateFence: '+ Contenedor', btnCreatePortal: '+ Portal carpeta', btnQuickHide: '👁 Ocultar / Mostrar (Ctrl+Alt+H)',
      fenceTplLbl: 'Plantillas rápidas:', tplApps: 'Apps', tplGames: 'Juegos', tplDocs: 'Documentos', tplMedia: 'Medios', tplDownloads: 'Descargas (Portal)', autoSortTitle: 'Reglas de autoordenamiento',
      navConverter: 'Conversor', convTitle: 'Conversor de archivos offline', convScanBtn: '↻ Escanear motores', convPickBtn: '+ Elegir archivos', convDropTitle: 'Arrastra archivos aquí o haz clic', convDropSub: '100% local · 1 a 100+ archivos · Enrutamiento A → B → C', convMergePdf: '📄 Unir en 1 PDF', convMergeZip: '📦 Empaquetar en ZIP', convTargetLbl: 'Formato de destino', convOptsTitle: 'Opciones de conversión', convQualLbl: 'Calidad', convMaxWLbl: 'Ancho máx. px (0 = original)', convRotLbl: 'Rotar', convGrayLbl: 'Escala de grises', convFlipLbl: 'Voltear horizontal', convStripLbl: 'Limpiar metadatos', convDateLbl: 'Conservar fecha', convTrashLbl: 'Original a Papelera', convRunBtn: '⚡ Convertir', convQueueLbl: 'Cola de procesamiento', convClearDone: 'Limpiar listos', convEnginesTitle: 'Gestor de motores (On-Demand)',
      ruleExtLbl: 'Extensiones (.exe,.pdf,.png)', ruleKwLbl: 'Palabra clave', ruleTargetLbl: 'Contenedor destino', btnAddSortRule: '+ Regla de orden', btnRunAutoSort: '⚡ Ordenar escritorio',
      dockTitle: 'Fancy Dock y Barra superior', dockEnable: 'Activar Fancy Dock (ampliación física)', topBarEnable: 'Activar barra superior (Top Bar)',
      dockPosLbl: 'Posición del dock', posLeft: 'Izquierda', posRight: 'Derecha', dockVisLbl: 'Visibilidad', dockFloating: 'Isla flotante', dockAlways: 'Siempre visible', dockSmart: 'Ocultación inteligente', dockShowRunning: 'Mostrar ventanas abiertas', dockHideTaskbar: 'Ocultar barra de tareas de Windows', dockReserveWorkArea: 'Reservar área de trabajo (sin superposición)', dockAddApp: '+ Añadir app al Dock', dockSizeLbl: 'Tamaño de iconos', shellAccentLbl: 'Color de acento', dockOpLbl: 'Opacidad del vidrio', dockRadLbl: 'Radio de esquinas', dockGlowLbl: 'Intensidad de brillo (Glow)', wgtSectionTitle: 'Widgets de cristal en escritorio', wgtCalLbl: 'Mini-calendario mensual', wgtWthLbl: 'Clima + CPU/RAM + Red', wgtMedLbl: 'Reproductor multimedia de cristal', shellPresetsLbl: 'Temas rápidos:', dockMagLbl: 'Ampliación',
      twmTitle: 'Gestor de ventanas (TWM) y Perfiles (.auradesk)', twmLayoutLbl: 'Diseño TWM', twmGapLbl: 'Márgenes (px)', btnTileNow: '⊞ Organizar ventanas (Ctrl+Alt+T)', btnSaveShell: '💾 Guardar entorno', btnExportWs: '📤 Exportar .auradesk', btnImportWs: '📥 Importar .auradesk',
      brushHint: 'Pinta la máscara (blanco = desenfoque, borrador = enfoque)', btnBrushPaint: '🖌 Desenfoque', btnBrushErase: '🧽 Enfoque', btnBrushClear: 'Limpiar',
      navEditor: 'Editor', navPlaylists: 'Listas', navSettings: 'Ajustes', navUpdates: 'Novedades',
      updTabTitle: 'Novedades en AuraWall', updTabSub: 'Historial de actualizaciones, correcciones y nuevas funciones.',
      peekBtn: 'Vista previa', peekHint: 'VISTA LIMPIA — SUELTA PARA VOLVER AL UI', hintPeek: 'vista', hintCmd: 'comandos',
      importBtn: '+ Importar', btnApply: 'Aplicar fondo', btnReset: 'Restablecer', btnSnapshot: 'Captura', btnFile: 'Archivo',
      btnAiUpscale: '✨ Reescalar IA', aiModelAnime: 'Anime / Arte (IA)', aiModelPhoto: 'Foto / Realismo (IA)', aiDlEngine: 'Descargando motor IA', aiUpscaling: 'Reescalando IA...', aiDoneToast: 'Guardado:',
      btnDelete: 'Eliminar', lblSceneParams: 'PARÁMETROS', inspEmpty: 'Selecciona un fondo para previsualizar y personalizar', inspNoParams: 'Este fondo no tiene parámetros editables.',
      sortDefault: 'Por defecto', sortCustom: 'Descargados primero', sortFav: '★ Favoritos primero', sortName: 'Por nombre (A–Z)', sortNameDesc: 'Por nombre (Z–A)', sortType: 'Por categoría', sortSize: 'Por tamaño',
      siteMoe: 'Anime, cyberpunk, fondos 4K MP4', siteMotion: 'Abstracto, juegos, neón, paisajes MP4', siteMylive: 'Gran colección de fondos de video gratis',
      siteHut: 'Fondos animados HD/4K populares', sitePexels: 'Videos 4K cinematográficos sin marca de agua', sitePixabay: 'Naturaleza, espacio y bucles de video',
      secPerf: 'Rendimiento y Automatización', lblFullscreen: 'En pantalla completa / juego',
      optFsPause: 'Pausar (ahorrar GPU/CPU)', optFsMute: 'Solo silenciar', optFsNone: 'No hacer nada',
      lblFps: 'Límite de FPS', lblPauseMax: 'Pausar con ventana maximizada',
      lblPauseBattery: 'Autopausa con batería y bloqueo',
      secAudio: 'Audio (WASAPI) y Monitores', lblAudioEnable: 'Capturar audio del sistema',
      lblAudioSens: 'Sensibilidad de audio', lblSpanMonitors: 'Clonar en todos los monitores',
      ambSoundLbl: 'Sonido ambiental (WebAudio)', ambOff: 'Apagado', ambRain: 'Lluvia suave', ambBrown: 'Enfoque profundo (Brown Noise)', ambSpace: 'Dron espacial', ambVolLbl: 'Volumen ambiental',
      secSystem: 'Sistema e Idioma', lblLanguage: 'Idioma de la interfaz', themeDynamic: '✦ Color auto del fondo (Dynamic)',
      idleTitle: 'Salvapantallas (Idle Cinema)', idle3: 'Tras 3 minutos', idle5: 'Tras 5 minutos', idle10: 'Tras 10 minutos', idle15: 'Tras 15 minutos', idle30: 'Tras 30 minutos',
      lblAutostart: 'Iniciar con Windows', lblMinimized: 'Iniciar minimizado',
      stabHibernate: 'Hibernación UI (0 MB en bandeja)', btnTrimRam: 'Liberar RAM', btnSaveSettings: 'Guardar ajustes',
      secUpdater: 'Actualizaciones', updHint: 'Comprueba o actualiza en 1 clic.',
      lblUpdateSource: 'Carpeta del proyecto', lblUpdateUrl: 'URL de manifiesto',
      btnCheckUpd: 'Buscar actualizaciones', btnLocalUpd: 'Actualizar y reiniciar', btnRemoteUpd: 'Descargar',
      catTitle: 'Instalar fondos desde sitios web', catDesc: 'Abre cualquier sitio en AuraWall y pulsa Download.', catOpenBtn: 'Abrir sitio',
      wsSearchPh: 'Buscar fondos animados en todos los sitios (anime, cyberpunk, space)...', wsSearchBtn: 'Buscar', wsAllSites: 'Todos', wsTypeLive: 'Fondos animados (Video)', wsTypeStatic: 'Fondos estáticos (Foto)', wsTypeAll: 'Todos juntos', wsDownloadBtn: 'Descargar', wsDownloading: 'Descargando', wsInstalled: 'Instalado', wsEmpty: 'Sin resultados — prueba otra palabra clave (anime, space, neon).', wsQualAll: 'Calidad: Auto (Máx)', wsQualEco: 'Eco / Lite (rápido)',
      clkTitle: 'Estudio de Reloj', clkEnable: 'Activar reloj sobre cualquier fondo',
      clkStyleLbl: 'Estilo', clkStyleGlass: 'Tarjeta de cristal (Glass HUD)', clkStyleNeon: 'Neón cyberpunk', clkStyleMin: 'Minimalista (sin marco)', clkStylePoster: 'Póster grande',
      clkFontLbl: 'Fuente', clkPosLbl: 'Posición', posCenter: 'Centro', posTopCenter: 'Arriba centro', posBotCenter: 'Abajo centro', posBotLeft: 'Abajo izquierda', posBotRight: 'Abajo derecha', posTopLeft: 'Arriba izquierda', posTopRight: 'Arriba derecha',
      clkSizeLbl: 'Tamaño fuente', clkGlowLbl: 'Brillo', opacityLbl: 'Opacidad', scaleLbl: 'Escala', clkTextColLbl: 'Color dígitos', clkGlowColLbl: 'Color neón',
      clk24h: 'Formato 24h', clkSec: 'Mostrar segundos', clkDate: 'Mostrar fecha', clkGlassBg: 'Fondo cristal (Blur)', clkGreetToggle: 'Saludo bajo el reloj',
      clkGreetLbl: 'Texto personalizado (vacío = saludo automático)', clkGreetPh: 'ej. WELCOME BACK o tu nombre...',
      visTitle: 'Visualizador de audio universal (WASAPI)', visEnable: 'Activar visualizador sobre cualquier fondo', visStyleLbl: 'Estilo visualizador',
      visBars: 'Barras espejo (abajo)', visWave: 'Onda neón (abajo)', visRing: 'Anillo orbital (centro)', visHeightLbl: 'Amplitud', visColorLbl: 'Color visualizador',
      curTitle: 'Estela interactiva del cursor', curEffectLbl: 'Efecto del cursor en el escritorio', curNone: 'Desactivado', curSparks: 'Chispas de hielo', curComet: 'Cometa neón', curRipples: 'Ondas de agua', curClickwave: 'Onda de clic', curColorLbl: 'Color estela',
      sysHudTitle: 'Monitor HUD del sistema (CPU / RAM)', sysHudEnable: 'Mostrar widget de CPU y RAM en el escritorio', sysHudPosLbl: 'Posición HUD',
      dimTitle: 'Atenuación nocturna (Night Dimmer)', dimStrengthLbl: 'Atenuar fondo', dimAutoNight: 'Auto-atenuar de noche (22:00 – 07:00)', dimWarmFilter: 'Filtro cálido (Eye Care)',
      npTitle: 'Reproduciendo ahora (Now Playing + Controles)', npSrcDefault: 'REPRODUCTOR', npNoTrack: 'Sin pista activa (abre Spotify / YT Music)', npEnable: 'Mostrar widget de música en el escritorio', npShowEq: 'Mini ecualizador', npShowSrc: 'Mostrar fuente (Spotify / YT)',
      npPosLbl: 'Posición widget música', npStyleGlass: 'Tarjeta cristal', npStyleNeon: 'Borde neón', npStylePill: 'Cápsula compacta',
      textColLbl: 'Color del texto', accentColLbl: 'Color acento / borde', freeXLbl: 'Posición libre X', freeYLbl: 'Posición libre Y', autoVal: 'Auto',
      npDragHint: 'Consejo: arrastra el widget directamente en el escritorio y usa ⏮ ⏯ ⏭ para cambiar de pista.',
      wthTitle: 'Clima en vivo en el escritorio (Weather HUD)', wthEnable: 'Mostrar clima en el escritorio', wthShowDet: 'Viento y humedad (estilo Tarjeta)', wthRefreshBtn: 'Actualizar clima',
      wthCityLbl: 'Ciudad (vacío = automático)', wthCityPh: 'ej. Madrid, Buenos Aires, México...', wthPosLbl: 'Posición widget clima', wthStyleLbl: 'Estilo widget clima', wthStylePill: 'Cápsula cristal', wthStyleCard: 'Tarjeta con viento y humedad', wthUnitLbl: 'Unidad temperatura', wthUnitC: 'Celsius (°C)', wthUnitF: 'Fahrenheit (°F)',
      edTitlePh: 'Nombre de escena...', edNewTpl: 'Nueva plantilla (Canvas + Audio)', edPreviewBtn: 'Vista previa', edCodeBtn: 'Código', edSaveBtn: 'Guardar y aplicar',
      plTitle: 'Presentación automática', plEnable: 'Activar cambio por temporizador', plNameLbl: 'Nombre', plIntervalLbl: 'Intervalo', plShuffleLbl: 'Aleatorio', plItemsLbl: 'Fondos', plSaveBtn: 'Guardar lista',
      dnTitle: 'Día / Noche — Cambio por hora', dnEnable: 'Cambiar fondo automáticamente mañana y noche', dnDayLbl: 'Fondo de día (desde h)', dnNightLbl: 'Fondo de noche (desde h)', dnSaveBtn: 'Guardar horario',
      appRuleTitle: 'Reglas por aplicación (Per-App Rules)', appRuleDesc: 'Al abrir una app (spotify, code, discord), AuraWall aplica su fondo automáticamente.', appRuleProcLbl: 'Nombre de proceso (sin .exe)', appRuleProcPh: 'spotify, code, discord...', appRuleWpLbl: 'Fondo para esta app', appRuleAddBtn: '+ Añadir regla',
      profTitle: 'Perfiles rápidos en 1 clic', profGamingSub: 'Autopausa en juegos · 30 FPS · 0% carga', profFocusSub: 'Reloj cristal · 30 FPS · Transición suave', profCinemaSub: '60 FPS · Entrada cine · Pantalla limpia', profPartySub: '60 FPS · Visualizador WASAPI · Chispas',
      ctxApply: 'Aplicar fondo', ctxFav: 'Favorito', ctxRename: 'Renombrar', ctxReset: 'Restablecer parámetros', ctxReveal: 'Mostrar en Explorador', ctxDelete: 'Eliminar',
      dropTitle: 'Suelta archivos para importar', urlModalTitle: 'Añadir página web como fondo', urlNameLbl: 'Título', urlAddrLbl: 'Dirección URL', btnCancel: 'Cancelar', btnAdd: 'Añadir',
      statusActive: 'Motor activo', maintToolsTitle: 'Mantenimiento, copias y herramientas Pro', btnReattach: 'Reconectar capa', devUpdTitle: 'Rutas avanzadas de actualización (Dev)', libEmpty: 'No se encontraron fondos con este filtro', libResetFilter: 'Restablecer filtros',
      cmdPh: 'Buscar fondos o comandos (pausa, 60 fps, reloj)...', changelogTitle: 'AuraWall Studio — Novedades', btnOk: 'Genial',
      searchPh: 'Buscar fondos, shaders, videos...', statusActive: 'Motor activo', statusPaused: 'En pausa', allMonitors: 'Todos los monitores',
      lblUiTheme: 'Tema de acento', lblTransition: 'Animación de aparición',
      optTrCin: '✦ Cinematográfica', optTrIris: '◎ Apertura radial', optTrSweep: '➔ Onda de luz', optTrFade: '◌ Fundido suave', optTrNone: '✕ Sin animación',
      lblGlobalHotkeys: 'Atajos globales: Ctrl+Alt+P pausa · M sonido · N siguiente · R aleatorio',
      btnExportBackup: 'Exportar copia', btnImportBackup: 'Restaurar', btnImportFolder: 'Importar carpeta',
      btnPruneMissing: 'Quitar rotos', btnClearCache: 'Limpiar caché', btnShortcuts: 'Crear accesos', btnOpenDataDir: 'Carpeta datos',
      lblAutoUpdate: 'Descargar e instalar actualizaciones de GitHub al iniciar',
      toastTheme: 'Tema actualizado', toastTransition: 'Animación actualizada',
      toastSaved: 'Ajustes guardados', toastApplied: 'Fondo aplicado'
    },
    it: {
      navTitle: 'NAVIGAZIONE', navLibrary: 'Libreria', navCatalog: 'Siti sfondi', navClock: 'Orologio (HUD)', navDesktop: 'Desktop OS',
      deskFencesTitle: 'Contenitori intelligenti (Fences) e Portali', fenceNamePh: 'Nome contenitore...', btnCreateFence: '+ Contenitore', btnCreatePortal: '+ Portale cartella', btnQuickHide: '👁 Nascondi / Mostra (Ctrl+Alt+H)',
      fenceTplLbl: 'Modelli rapidi:', tplApps: 'App', tplGames: 'Giochi', tplDocs: 'Documenti', tplMedia: 'Media', tplDownloads: 'Download (Portale)', autoSortTitle: 'Regole di ordinamento automatico',
      navConverter: 'Convertitore', convTitle: 'Convertitore file offline', convScanBtn: '↻ Aggiorna motori', convPickBtn: '+ Scegli file', convDropTitle: 'Trascina i file qui o clicca per scegliere', convDropSub: '100% locale · 1–100+ file · Percorso A → B → C', convMergePdf: '📄 Unisci in 1 PDF', convMergeZip: '📦 Comprimi in ZIP', convTargetLbl: 'Formato di destinazione', convOptsTitle: 'Opzioni di conversione', convQualLbl: 'Qualità', convMaxWLbl: 'Larghezza max px (0 = originale)', convRotLbl: 'Ruota', convGrayLbl: 'Scala di grigi', convFlipLbl: 'Capovolgi', convStripLbl: 'Rimuovi metadati', convDateLbl: 'Mantieni data', convTrashLbl: 'Originale nel Cestino', convRunBtn: '⚡ Converti', convQueueLbl: 'Coda di elaborazione', convClearDone: 'Pulisci completati', convEnginesTitle: 'Gestore motori (On-Demand)',
      ruleExtLbl: 'Estensioni (.exe,.pdf,.png)', ruleKwLbl: 'Parola chiave', ruleTargetLbl: 'Contenitore target', btnAddSortRule: '+ Regola ordine', btnRunAutoSort: '⚡ Ordina desktop',
      dockTitle: 'Fancy Dock e Barra superiore', dockEnable: 'Attiva Fancy Dock (ingrandimento fisico)', topBarEnable: 'Attiva barra di stato superiore',
      dockPosLbl: 'Posizione dock', posLeft: 'Sinistra', posRight: 'Destra', dockVisLbl: 'Visibilità', dockFloating: 'Isola flottante', dockAlways: 'Sempre in primo piano', dockSmart: 'Auto-nascondi smart', dockShowRunning: 'Mostra finestre aperte', dockHideTaskbar: 'Nascondi barra delle applicazioni Windows', dockReserveWorkArea: 'Riserva area di lavoro (nessuna sovrapposizione)', dockAddApp: '+ Aggiungi app al Dock', dockSizeLbl: 'Dimensione icone', shellAccentLbl: 'Colore accento shell', dockOpLbl: 'Opacità vetro', dockRadLbl: 'Raggio angoli', dockGlowLbl: 'Intensità bagliore (Glow)', wgtSectionTitle: 'Widget vetro sul desktop', wgtCalLbl: 'Mini-calendario mensile', wgtWthLbl: 'Meteo + CPU/RAM + Rete', wgtMedLbl: 'Player multimediale vetro', shellPresetsLbl: 'Temi rapidi:', dockMagLbl: 'Ingrandimento',
      twmTitle: 'Tiling Window Manager (TWM) e Profili (.auradesk)', twmLayoutLbl: 'Layout TWM', twmGapLbl: 'Spazi (px)', btnTileNow: '⊞ Affianca finestre (Ctrl+Alt+T)', btnSaveShell: '💾 Salva shell', btnExportWs: '📤 Esporta .auradesk', btnImportWs: '📥 Importa .auradesk',
      brushHint: 'Dipingi maschera (bianco = sfocato, gomma = nitido)', btnBrushPaint: '🖌 Sfocatura', btnBrushErase: '🧽 Fuoco', btnBrushClear: 'Pulisci',
      navEditor: 'Editor', navPlaylists: 'Playlist', navSettings: 'Impostazioni', navUpdates: 'Novità',
      updTabTitle: 'Novità in AuraWall', updTabSub: 'Cronologia completa di aggiornamenti, correzioni e nuove funzioni.',
      peekBtn: 'Anteprima', peekHint: 'ANTEPRIMA PULITA — RILASCIA PER L’UI', hintPeek: 'anteprima', hintCmd: 'comandi',
      importBtn: '+ Importa', btnApply: 'Applica sfondo', btnReset: 'Ripristina', btnSnapshot: 'Istantanea', btnFile: 'File',
      btnAiUpscale: '✨ Upscale IA', aiModelAnime: 'Anime / Arte (IA)', aiModelPhoto: 'Foto / Realismo (IA)', aiDlEngine: 'Scaricamento motore IA', aiUpscaling: 'Upscale IA...', aiDoneToast: 'Salvato:',
      btnDelete: 'Elimina', lblSceneParams: 'PARAMETRI SCENA', inspEmpty: 'Seleziona uno sfondo per l’anteprima e la personalizzazione', inspNoParams: 'Questo sfondo non ha parametri modificabili.',
      sortDefault: 'Predefinito', sortCustom: 'Scaricati prima', sortFav: '★ Prima i preferiti', sortName: 'Per nome (A–Z)', sortNameDesc: 'Per nome (Z–A)', sortType: 'Per categoria', sortSize: 'Per dimensione',
      siteMoe: 'Anime, cyberpunk, sfondi 4K MP4', siteMotion: 'Astratti, gaming, neon, paesaggi MP4', siteMylive: 'Vasta raccolta di sfondi video gratuiti',
      siteHut: 'Sfondi animati HD/4K popolari', sitePexels: 'Video 4K cinematografici senza filigrana', sitePixabay: 'Natura, spazio e loop video',
      secPerf: 'Prestazioni e Automazione', lblFullscreen: 'Con app/gioco a schermo intero',
      optFsPause: 'Metti in pausa (GPU/CPU)', optFsMute: 'Solo muto', optFsNone: 'Nessuna azione',
      lblFps: 'Limite FPS', lblPauseMax: 'Pausa con finestra ingrandita',
      lblPauseBattery: 'Pausa a batteria e blocco schermo',
      secAudio: 'Audio (WASAPI) e Monitor', lblAudioEnable: 'Cattura audio di sistema',
      lblAudioSens: 'Sensibilità audio', lblSpanMonitors: 'Clona su tutti i monitor',
      ambSoundLbl: 'Suono ambientale (WebAudio)', ambOff: 'Spento', ambRain: 'Pioggia leggera', ambBrown: 'Focus profondo (Brown Noise)', ambSpace: 'Drone spaziale', ambVolLbl: 'Volume ambientale',
      secSystem: 'Sistema e Lingua', lblLanguage: 'Lingua interfaccia', themeDynamic: '✦ Colore auto sfondo (Dynamic)',
      idleTitle: 'Salvaschermo (Idle Cinema)', idle3: 'Dopo 3 minuti', idle5: 'Dopo 5 minuti', idle10: 'Dopo 10 minuti', idle15: 'Dopo 15 minuti', idle30: 'Dopo 30 minuti',
      lblAutostart: 'Avvia con Windows', lblMinimized: 'Avvia nella tray',
      stabHibernate: 'Ibernazione UI (0 MB in tray)', btnTrimRam: 'Libera RAM', btnSaveSettings: 'Salva impostazioni',
      secUpdater: 'Aggiornamenti', updHint: 'Controlla o aggiorna in 1 clic.',
      lblUpdateSource: 'Cartella progetto', lblUpdateUrl: 'URL manifest',
      btnCheckUpd: 'Controlla aggiornamenti', btnLocalUpd: 'Aggiorna e riavvia', btnRemoteUpd: 'Scarica',
      catTitle: 'Installa sfondi da siti web', catDesc: 'Apri qualsiasi sito nel browser AuraWall e clicca Download.', catOpenBtn: 'Apri sito',
      wsSearchPh: 'Cerca sfondi animati su tutti i siti (anime, cyberpunk, space)...', wsSearchBtn: 'Cerca', wsAllSites: 'Tutti i siti', wsTypeLive: 'Sfondi animati (Video)', wsTypeStatic: 'Sfondi statici (Foto)', wsTypeAll: 'Tutti insieme', wsDownloadBtn: 'Scarica', wsDownloading: 'Scaricamento', wsInstalled: 'Installato', wsEmpty: 'Nessun risultato — prova un’altra parola chiave (anime, space, neon).', wsQualAll: 'Qualità: Auto (Max)', wsQualEco: 'Eco / Lite (veloce)',
      clkTitle: 'Studio Orologio', clkEnable: 'Mostra orologio su qualsiasi sfondo',
      clkStyleLbl: 'Stile', clkStyleGlass: 'Scheda vetro (Glass HUD)', clkStyleNeon: 'Neon cyberpunk', clkStyleMin: 'Minimal (senza cornice)', clkStylePoster: 'Poster grande',
      clkFontLbl: 'Carattere', clkPosLbl: 'Posizione', posCenter: 'Centro', posTopCenter: 'In alto centro', posBotCenter: 'In basso centro', posBotLeft: 'In basso sinistra', posBotRight: 'In basso destra', posTopLeft: 'In alto sinistra', posTopRight: 'In alto destra',
      clkSizeLbl: 'Dimensione testo', clkGlowLbl: 'Bagliore', opacityLbl: 'Opacità', scaleLbl: 'Scala', clkTextColLbl: 'Colore cifre', clkGlowColLbl: 'Colore neon',
      clk24h: 'Formato 24 ore', clkSec: 'Mostra secondi', clkDate: 'Mostra data', clkGlassBg: 'Sfondo vetro (Blur)', clkGreetToggle: 'Saluto sotto l’orologio',
      clkGreetLbl: 'Testo personalizzato (vuoto = saluto auto)', clkGreetPh: 'es. WELCOME BACK o il tuo nome...',
      visTitle: 'Visualizzatore audio universale (WASAPI)', visEnable: 'Attiva visualizzatore su qualsiasi sfondo', visStyleLbl: 'Stile visualizzatore',
      visBars: 'Barre specchio (basso)', visWave: 'Onda neon (basso)', visRing: 'Anello orbitale (centro)', visHeightLbl: 'Ampiezza', visColorLbl: 'Colore visualizzatore',
      curTitle: 'Scia interattiva del cursore', curEffectLbl: 'Effetto cursore sul desktop', curNone: 'Disattivato', curSparks: 'Scintille di ghiaccio', curComet: 'Cometa neon', curRipples: 'Onde d’acqua', curClickwave: 'Onda al clic', curColorLbl: 'Colore scia',
      sysHudTitle: 'Monitor HUD di sistema (CPU / RAM)', sysHudEnable: 'Mostra widget CPU e RAM sul desktop', sysHudPosLbl: 'Posizione HUD',
      dimTitle: 'Oscuramento notturno (Night Dimmer)', dimStrengthLbl: 'Oscura sfondo', dimAutoNight: 'Auto-oscura di notte (22:00 – 07:00)', dimWarmFilter: 'Filtro caldo (Eye Care)',
      npTitle: 'In riproduzione (Now Playing + Controlli)', npSrcDefault: 'LETTORE MEDIA', npNoTrack: 'Nessuna traccia attiva (apri Spotify / YT Music)', npEnable: 'Mostra widget musica sul desktop', npShowEq: 'Mini equalizzatore', npShowSrc: 'Mostra sorgente (Spotify / YT)',
      npPosLbl: 'Posizione widget musica', npStyleGlass: 'Scheda vetro', npStyleNeon: 'Bordo neon', npStylePill: 'Capsula compatta',
      textColLbl: 'Colore testo', accentColLbl: 'Colore accento / bordo', freeXLbl: 'Posizione libera X', freeYLbl: 'Posizione libera Y', autoVal: 'Auto',
      npDragHint: 'Consiglio: trascina il widget direttamente sul desktop e clicca ⏮ ⏯ ⏭ per cambiare brano!',
      wthTitle: 'Meteo live sul desktop (Weather HUD)', wthEnable: 'Mostra meteo sul desktop', wthShowDet: 'Vento e umidità (stile Scheda)', wthRefreshBtn: 'Aggiorna meteo',
      wthCityLbl: 'Città (vuoto = automatico)', wthCityPh: 'es. Roma, Milano, Torino...', wthPosLbl: 'Posizione widget meteo', wthStyleLbl: 'Stile widget meteo', wthStylePill: 'Capsula vetro', wthStyleCard: 'Scheda con vento e umidità', wthUnitLbl: 'Unità temperatura', wthUnitC: 'Celsius (°C)', wthUnitF: 'Fahrenheit (°F)',
      edTitlePh: 'Nome scena...', edNewTpl: 'Nuovo modello (Canvas + Audio)', edPreviewBtn: 'Anteprima', edCodeBtn: 'Codice', edSaveBtn: 'Salva e applica',
      plTitle: 'Slideshow automatico', plEnable: 'Attiva cambio a timer', plNameLbl: 'Nome', plIntervalLbl: 'Intervallo', plShuffleLbl: 'Casuale', plItemsLbl: 'Sfondi', plSaveBtn: 'Salva playlist',
      dnTitle: 'Giorno / Notte — Cambio automatico', dnEnable: 'Cambia sfondo automaticamente mattina e sera', dnDayLbl: 'Sfondo giorno (dalle)', dnNightLbl: 'Sfondo notte (dalle)', dnSaveBtn: 'Salva orario',
      appRuleTitle: 'Regole per app (Per-App Rules)', appRuleDesc: 'Quando apri un’app (spotify, code, discord), AuraWall applica lo sfondo scelto.', appRuleProcLbl: 'Nome processo (senza .exe)', appRuleProcPh: 'spotify, code, discord...', appRuleWpLbl: 'Sfondo per questa app', appRuleAddBtn: '+ Aggiungi regola',
      profTitle: 'Profili rapidi in 1 clic', profGamingSub: 'Autopausa nei giochi · 30 FPS · 0% carico', profFocusSub: 'Orologio vetro · 30 FPS · Dissolvenza', profCinemaSub: '60 FPS · Ingresso cinema · Schermo pulito', profPartySub: '60 FPS · Visualizzatore WASAPI · Scintille',
      ctxApply: 'Applica sfondo', ctxFav: 'Preferito', ctxRename: 'Rinomina', ctxReset: 'Ripristina parametri', ctxReveal: 'Mostra in Esplora file', ctxDelete: 'Elimina',
      dropTitle: 'Rilascia i file per importare', urlModalTitle: 'Aggiungi pagina web come sfondo', urlNameLbl: 'Titolo', urlAddrLbl: 'Indirizzo URL', btnCancel: 'Annulla', btnAdd: 'Aggiungi',
      statusActive: 'Motore attivo', maintToolsTitle: 'Manutenzione, backup e strumenti Pro', btnReattach: 'Ricollega livello', devUpdTitle: 'Percorsi aggiornamento avanzati (Dev)', libEmpty: 'Nessuno sfondo corrisponde al filtro', libResetFilter: 'Reimposta filtri',
      cmdPh: 'Cerca sfondi o comandi (pausa, 60 fps, orologio)...', changelogTitle: 'AuraWall Studio — Novità', btnOk: 'Perfetto',
      searchPh: 'Cerca sfondi, shader, video...', statusActive: 'Motore attivo', statusPaused: 'In pausa', allMonitors: 'Tutti i monitor',
      lblUiTheme: 'Tema accento', lblTransition: 'Animazione comparsa sfondo',
      optTrCin: '✦ Cinematografica', optTrIris: '◎ Apertura radiale', optTrSweep: '➔ Onda luminosa', optTrFade: '◌ Dissolvenza', optTrNone: '✕ Nessuna animazione',
      lblGlobalHotkeys: 'Scorciatoie globali: Ctrl+Alt+P pausa · M audio · N avanti · R casuale',
      btnExportBackup: 'Esporta backup', btnImportBackup: 'Ripristina', btnImportFolder: 'Importa cartella',
      btnPruneMissing: 'Rimuovi mancanti', btnClearCache: 'Svuota cache', btnShortcuts: 'Crea collegamenti', btnOpenDataDir: 'Cartella dati',
      lblAutoUpdate: 'Scarica e installa automaticamente gli aggiornamenti GitHub',
      toastTheme: 'Tema aggiornato', toastTransition: 'Animazione aggiornata',
      toastSaved: 'Impostazioni salvate', toastApplied: 'Sfondo applicato'
    },
    ja: {
      navTitle: 'ナビゲーション', navLibrary: 'ライブラリ', navCatalog: '壁紙サイト', navClock: '時計 (HUD)', navDesktop: 'デスクトップ OS',
      deskFencesTitle: 'スマートコンテナ (Fences) ＆ フォルダポータル', fenceNamePh: 'コンテナ名...', btnCreateFence: '+ コンテナ', btnCreatePortal: '+ フォルダポータル', btnQuickHide: '👁 表示切替 (Ctrl+Alt+H)',
      fenceTplLbl: 'クイックテンプレート:', tplApps: 'アプリ', tplGames: 'ゲーム', tplDocs: 'ドキュメント', tplMedia: 'メディア', tplDownloads: 'ダウンロード (ポータル)', autoSortTitle: 'デスクトップ自動整理ルール',
      navConverter: 'コンバーター', convTitle: 'オフラインファイル変換', convScanBtn: '↻ エンジン更新', convPickBtn: '+ ファイル選択', convDropTitle: 'ここにファイルをドロップまたはクリック', convDropSub: '100%ローカル処理 · 最大100+ファイル一括 · A → B → C 自動変換', convMergePdf: '📄 1つのPDFに結合', convMergeZip: '📦 1つのZIPに圧縮', convTargetLbl: '出力形式を選択', convOptsTitle: '変換オプション', convQualLbl: '品質', convMaxWLbl: '最大幅 px (0 = 元サイズ)', convRotLbl: '回転', convGrayLbl: 'グレースケール', convFlipLbl: '左右反転', convStripLbl: 'メタデータ削除', convDateLbl: '更新日時を保持', convTrashLbl: '元ファイルをごみ箱へ', convRunBtn: '⚡ 変換開始', convQueueLbl: '処理キュー', convClearDone: '完了済みをクリア', convEnginesTitle: 'オンデマンド・エンジン管理',
      ruleExtLbl: '拡張子 (.exe,.pdf,.png)', ruleKwLbl: 'キーワード', ruleTargetLbl: '対象コンテナ', btnAddSortRule: '+ 自動仕分けルール', btnRunAutoSort: '⚡ デスクトップを整理',
      dockTitle: 'Fancy Dock ＆ 上部ステータスバー', dockEnable: 'Fancy Dockを有効化（拡大アニメーション）', topBarEnable: '上部ステータスバー (Top Bar) を有効化',
      dockPosLbl: 'ドック位置', posLeft: '左', posRight: '右', dockVisLbl: '表示モード', dockFloating: 'フローティング', dockAlways: '常に最前面', dockSmart: 'スマート自動非表示', dockShowRunning: '実行中のウィンドウを表示', dockHideTaskbar: 'Windowsタスクバーを非表示', dockReserveWorkArea: '作業領域を確保（ウィンドウの重なりを防止）', dockAddApp: '+ ドックにアプリを追加', dockSizeLbl: 'ドックアイコンサイズ', shellAccentLbl: 'シェルアクセントカラー', dockOpLbl: 'ガラスの不透明度', dockRadLbl: '角丸の半径', dockGlowLbl: '発光強度 (Glow)', wgtSectionTitle: 'ガラスデスクトップウィジェット', wgtCalLbl: '月間カレンダー', wgtWthLbl: '天気 + CPU/RAM + 通信', wgtMedLbl: 'ガラスメディアプレーヤー', shellPresetsLbl: 'クイックテーマ:', dockMagLbl: 'ホバー拡大率',
      twmTitle: 'タイリングウィンドウ管理 (TWM) ＆ プリセット (.auradesk)', twmLayoutLbl: 'レイアウト', twmGapLbl: '余白 (px)', btnTileNow: '⊞ ウィンドウ整列 (Ctrl+Alt+T)', btnSaveShell: '💾 シェル設定を保存', btnExportWs: '📤 .auradesk書出', btnImportWs: '📥 .auradesk読込',
      brushHint: 'ぼかしマスクを描画（白＝ぼかし、消しゴム＝鮮明）', btnBrushPaint: '🖌 ぼかし', btnBrushErase: '🧽 フォーカス', btnBrushClear: 'クリア',
      navEditor: 'シーン編集', navPlaylists: 'プレイリスト', navSettings: '設定', navUpdates: '更新情報',
      updTabTitle: 'AuraWall の新機能', updTabSub: 'アップデート、修正、新機能の履歴。',
      peekBtn: 'プレビュー', peekHint: 'クリーン表示 — 離すとUIに戻ります', hintPeek: 'プレビュー', hintCmd: 'コマンド',
      importBtn: '+ 追加', btnApply: '壁紙を適用', btnReset: 'リセット', btnSnapshot: 'スナップ', btnFile: 'ファイル',
      btnAiUpscale: '✨ AI 高画質化', aiModelAnime: 'アニメ・イラスト (AI)', aiModelPhoto: '写真・実写 (AI)', aiDlEngine: 'AIエンジン取得中', aiUpscaling: 'AI高画質化中...', aiDoneToast: '保存完了:',
      btnDelete: '削除', lblSceneParams: 'シーン設定', inspEmpty: '壁紙を選択してプレビューと設定を行います', inspNoParams: 'この壁紙には調整可能なパラメータがありません。',
      sortDefault: 'デフォルト', sortCustom: 'ダウンロード優先', sortFav: '★ お気に入り優先', sortName: '名前順 (A–Z)', sortNameDesc: '名前逆順 (Z–A)', sortType: 'カテゴリ順', sortSize: 'サイズ順',
      siteMoe: 'アニメ・サイバーパンク・4K MP4壁紙', siteMotion: '抽象・ゲーム・ネオン・風景 MP4', siteMylive: '無料ライブ壁紙の大規模コレクション',
      siteHut: '人気のHD/4Kライブ背景', sitePexels: '透かしなしの4Kシネマティック動画', sitePixabay: '自然・宇宙・背景ループ動画',
      secPerf: 'パフォーマンスと自動化', lblFullscreen: 'フルスクリーンアプリ実行時',
      optFsPause: '一時停止 (GPU/CPU節約)', optFsMute: 'ミュートのみ', optFsNone: '何もしない',
      lblFps: 'FPS上限', lblPauseMax: '最大化ウィンドウでも一時停止',
      lblPauseBattery: 'バッテリー駆動時とロック時に一時停止',
      secAudio: 'オーディオ (WASAPI) とモニター', lblAudioEnable: 'システム音声をキャプチャ',
      lblAudioSens: 'オーディオ感度', lblSpanMonitors: '全モニターに複製',
      ambSoundLbl: '環境音 (WebAudio)', ambOff: 'オフ', ambRain: 'やさしい雨音', ambBrown: '集中ブラウンノイズ', ambSpace: '宇宙ドローン', ambVolLbl: '環境音の音量',
      secSystem: 'システムと言語', lblLanguage: '表示言語 / Language', themeDynamic: '✦ 壁紙から自動配色 (Dynamic)',
      idleTitle: 'スクリーンセーバー (Idle Cinema)', idle3: '3分後', idle5: '5分後', idle10: '10分後', idle15: '15分後', idle30: '30分後',
      lblAutostart: 'Windows起動時に自動起動', lblMinimized: 'トレイに最小化して起動',
      stabHibernate: 'UI休止モード (トレイ時 0 MB)', btnTrimRam: 'メモリ解放', btnSaveSettings: '設定を保存',
      secUpdater: 'アップデート', updHint: '更新を確認するか1クリックで更新。',
      lblUpdateSource: 'プロジェクトフォルダ', lblUpdateUrl: 'マニフェストURL',
      btnCheckUpd: '更新を確認', btnLocalUpd: '1クリック更新＆再起動', btnRemoteUpd: 'ダウンロード',
      catTitle: 'Webサイトから壁紙を1クリック導入', catDesc: '内蔵ブラウザでDownloadを押すだけで自動適用されます。', catOpenBtn: 'サイトを開く',
      wsSearchPh: '全サイトからライブ壁紙を検索 (anime, cyberpunk, space, cars)...', wsSearchBtn: '検索', wsAllSites: '全サイト', wsTypeLive: 'ライブ壁紙 (動画)', wsTypeStatic: '通常壁紙 (静止画)', wsTypeAll: 'すべて表示', wsDownloadBtn: 'ダウンロード', wsDownloading: 'ダウンロード中', wsInstalled: '適用済み', wsEmpty: '見つかりませんでした。別のキーワードを試してください。', wsQualAll: '画質: 自動 (最高)', wsQualEco: 'Eco / Lite (軽量)',
      clkTitle: '時計オーバーレイ設定', clkEnable: 'すべての壁紙の上に時計を表示',
      clkStyleLbl: 'スタイル', clkStyleGlass: 'グラスカード (Glass HUD)', clkStyleNeon: 'ネオンサイバー', clkStyleMin: 'ミニマル (枠なし)', clkStylePoster: 'ボールドポスター',
      clkFontLbl: 'フォント', clkPosLbl: '表示位置', posCenter: '中央', posTopCenter: '上中央', posBotCenter: '下中央', posBotLeft: '左下', posBotRight: '右下', posTopLeft: '左上', posTopRight: '右上',
      clkSizeLbl: '文字サイズ', clkGlowLbl: 'グロー強度', opacityLbl: '不透明度', scaleLbl: '拡大率', clkTextColLbl: '文字色', clkGlowColLbl: 'ネオン色',
      clk24h: '24時間表示', clkSec: '秒を表示', clkDate: '日付を表示', clkGlassBg: 'ガラス背景 (ぼかし)', clkGreetToggle: '時計下の挨拶テキスト',
      clkGreetLbl: 'カスタムテキスト (空欄＝時間帯の自動挨拶)', clkGreetPh: '例: WELCOME BACK など...',
      visTitle: 'オーディオビジュアライザー (WASAPI)', visEnable: 'すべての壁紙にビジュアライザーを表示', visStyleLbl: 'スタイル',
      visBars: 'ミラーバー (下部)', visWave: 'ネオンウェーブ (下部)', visRing: 'オービタルリング (中央)', visHeightLbl: '振幅の高さ', visColorLbl: '色',
      curTitle: 'インタラクティブ・カーソル軌跡', curEffectLbl: 'デスクトップのカーソル効果', curNone: 'オフ', curSparks: '氷のスパーク', curComet: 'ネオンコメット', curRipples: '水面の波紋', curClickwave: 'クリック衝撃波', curColorLbl: '軌跡の色',
      sysHudTitle: 'システムHUDモニター (CPU / RAM)', sysHudEnable: 'デスクトップにCPU/RAMウィジェットを表示', sysHudPosLbl: 'HUD位置',
      dimTitle: 'ナイトディマー＆目の保護', dimStrengthLbl: '壁紙の暗さ', dimAutoNight: '夜間自動調光 (22:00 – 07:00)', dimWarmFilter: '暖色ナイトフィルター',
      npTitle: '再生中 (Now Playing + トラック操作)', npSrcDefault: 'メディアプレーヤー', npNoTrack: '再生中の曲なし (Spotify / YT Musicを起動)', npEnable: 'デスクトップに再生中ウィジェットを表示', npShowEq: 'ミニイコライザー', npShowSrc: 'ソース表示 (Spotify / YT)',
      npPosLbl: '音楽ウィジェット位置', npStyleGlass: 'グラスカード', npStyleNeon: 'ネオン枠', npStylePill: 'コンパクトピル',
      textColLbl: '文字色', accentColLbl: 'アクセント / 枠色', freeXLbl: '自由位置 X', freeYLbl: '自由位置 Y', autoVal: '自動',
      npDragHint: 'ヒント: デスクトップ上でウィジェットを直接ドラッグ移動でき、⏮ ⏯ ⏭ ボタンで曲送りできます！',
      wthTitle: 'ライブ天気ウィジェット (Weather HUD)', wthEnable: 'デスクトップに天気を表示', wthShowDet: '風速と湿度 (カードスタイル)', wthRefreshBtn: '天気を更新',
      wthCityLbl: '都市名 (空欄＝自動検出)', wthCityPh: '例: Tokyo, Osaka, Kyoto...', wthPosLbl: '天気ウィジェット位置', wthStyleLbl: '天気スタイル', wthStylePill: 'グラスピル', wthStyleCard: '風・湿度カード', wthUnitLbl: '温度単位', wthUnitC: '摂氏 (°C)', wthUnitF: '華氏 (°F)',
      edTitlePh: 'シーン名...', edNewTpl: '新規テンプレート (Canvas + Audio)', edPreviewBtn: 'プレビュー', edCodeBtn: 'コード', edSaveBtn: '保存して適用',
      plTitle: '自動スライドショー', plEnable: 'タイマー切替を有効化', plNameLbl: '名前', plIntervalLbl: '間隔', plShuffleLbl: 'シャッフル', plItemsLbl: '壁紙一覧', plSaveBtn: '保存',
      dnTitle: '昼 / 夜 — 時間帯自動切替', dnEnable: '朝と夜に壁紙を自動で切り替え', dnDayLbl: '昼の壁紙 (開始時)', dnNightLbl: '夜の壁紙 (開始時)', dnSaveBtn: 'スケジュール保存',
      appRuleTitle: 'アプリ別ルール (Per-App Rules)', appRuleDesc: '指定アプリ (spotify, code, discord) を開くと自動で壁紙を切り替えます。', appRuleProcLbl: 'プロセス名 (.exe不要)', appRuleProcPh: 'spotify, code, discord...', appRuleWpLbl: 'このアプリ用の壁紙', appRuleAddBtn: '+ ルール追加',
      profTitle: '1クリック・プロファイル', profGamingSub: 'ゲーム中一時停止 · 30 FPS · 負荷0%', profFocusSub: 'グラス時計 · 30 FPS · スムーズ', profCinemaSub: '60 FPS · シネマ演出 · クリーン', profPartySub: '60 FPS · WASAPI連動 · スパーク',
      ctxApply: '壁紙を適用', ctxFav: 'お気に入り', ctxRename: '名前変更', ctxReset: 'パラメータ初期化', ctxReveal: 'エクスプローラーで開く', ctxDelete: '削除',
      dropTitle: 'ファイルをドロップしてインポート', urlModalTitle: 'Webページを壁紙に追加', urlNameLbl: 'タイトル', urlAddrLbl: 'URLアドレス', btnCancel: 'キャンセル', btnAdd: '追加',
      statusActive: 'エンジン稼働中', maintToolsTitle: 'メンテナンス・バックアップ・Proツール', btnReattach: 'レイヤー再接続', devUpdTitle: '高度な更新パス (Dev)', libEmpty: '条件に一致する壁紙が見つかりません', libResetFilter: 'フィルターをリセット',
      cmdPh: '壁紙やコマンドを検索 (一時停止, 60 fps, 時計)...', changelogTitle: 'AuraWall Studio — 更新履歴', btnOk: 'OK',
      searchPh: '壁紙・シェーダーを検索...', statusActive: 'エンジン稼働中', statusPaused: '一時停止', allMonitors: 'すべてのモニター',
      lblUiTheme: 'アクセントテーマ', lblTransition: '壁紙の切り替えアニメーション',
      optTrCin: '✦ シネマティック', optTrIris: '◎ アイリス展開', optTrSweep: '➔ ライトスウィープ', optTrFade: '◌ スムーズフェード', optTrNone: '✕ アニメーションなし',
      lblGlobalHotkeys: 'ホットキー: Ctrl+Alt+P 一時停止 · M 消音 · N 次へ · R ランダム',
      btnExportBackup: 'バックアップ', btnImportBackup: '復元', btnImportFolder: 'フォルダ追加',
      btnPruneMissing: '欠損削除', btnClearCache: 'キャッシュ削除', btnShortcuts: 'ショートカット作成', btnOpenDataDir: 'データフォルダ',
      lblAutoUpdate: '起動時にGitHubから自動で更新をダウンロード＆適用',
      toastTheme: 'テーマを更新しました', toastTransition: 'アニメーションを更新しました',
      toastSaved: '設定を保存しました', toastApplied: '壁紙を適用しました'
    },
    ko: {
      navTitle: '탐색', navLibrary: '라이브러리', navCatalog: '배경 사이트', navClock: '시계 (HUD)', navDesktop: '데스크톱 OS',
      deskFencesTitle: '스마트 컨테이너 (Fences) 및 폴더 포털', fenceNamePh: '컨테이너 이름...', btnCreateFence: '+ 컨테이너', btnCreatePortal: '+ 폴더 포털', btnQuickHide: '👁 숨기기 / 표시 (Ctrl+Alt+H)',
      fenceTplLbl: '빠른 템플릿:', tplApps: '앱', tplGames: '게임', tplDocs: '문서', tplMedia: '미디어', tplDownloads: '다운로드 (포털)', autoSortTitle: '바탕화면 자동 정렬 규칙',
      navConverter: '변환기', convTitle: '오프라인 파일 변환기', convScanBtn: '↻ 엔진 스캔', convPickBtn: '+ 파일 선택', convDropTitle: '여기에 파일을 놓거나 클릭하여 선택', convDropSub: '100% 로컬 오프라인 · 1~100+ 파일 일괄 · A → B → C 자동 경로', convMergePdf: '📄 PDF로 병합', convMergeZip: '📦 ZIP으로 압축', convTargetLbl: '대상 형식 선택', convOptsTitle: '변환 옵션', convQualLbl: '품질', convMaxWLbl: '최대 너비 px (0 = 원본)', convRotLbl: '회전', convGrayLbl: '흑백 (그레이스케일)', convFlipLbl: '좌우 반전', convStripLbl: '메타데이터 제거', convDateLbl: '파일 날짜 유지', convTrashLbl: '원본 휴지통으로 이동', convRunBtn: '⚡ 변환 시작', convQueueLbl: '처리 대기열', convClearDone: '완료 항목 지우기', convEnginesTitle: '온디맨드 엔진 관리자',
      ruleExtLbl: '확장자 (.exe,.pdf,.png)', ruleKwLbl: '제목 키워드', ruleTargetLbl: '대상 컨테이너', btnAddSortRule: '+ 자동 정렬 규칙', btnRunAutoSort: '⚡ 바탕화면 정리 실행',
      dockTitle: 'Fancy Dock 및 상단 상태 바', dockEnable: 'Fancy Dock 활성화 (확대 애니메이션)', topBarEnable: '상단 상태 바 (Top Bar) 활성화',
      dockPosLbl: '독 위치', posLeft: '왼쪽', posRight: '오른쪽', dockVisLbl: '표시 모드', dockFloating: '플로팅 아일랜드', dockAlways: '항상 위에 표시', dockSmart: '스마트 자동 숨김', dockShowRunning: '실행 중인 창 표시', dockHideTaskbar: 'Windows 작업 표시줄 숨기기', dockReserveWorkArea: '작업 영역 예약 (창 겹침 방지)', dockAddApp: '+ 독에 앱 추가', dockSizeLbl: '독 아이콘 크기', shellAccentLbl: '셸 강조 색상', dockOpLbl: '유리 투명도', dockRadLbl: '모서리 둥글기', dockGlowLbl: '발광 강도 (Glow)', wgtSectionTitle: '글래스 데스크톱 위젯', wgtCalLbl: '월간 미니 달력', wgtWthLbl: '날씨 + CPU/RAM + 네트워크', wgtMedLbl: '글래스 미디어 플레이어', shellPresetsLbl: '빠른 테마:', dockMagLbl: '호버 확대',
      twmTitle: '타일링 창 관리자 (TWM) 및 프리셋 (.auradesk)', twmLayoutLbl: '타일링 레이아웃', twmGapLbl: '여백 (px)', btnTileNow: '⊞ 창 정렬 (Ctrl+Alt+T)', btnSaveShell: '💾 셸 설정 저장', btnExportWs: '📤 .auradesk 내보내기', btnImportWs: '📥 .auradesk 가져오기',
      brushHint: '블러 마스크 그리기 (흰색 = 블러, 지우개 = 선명)', btnBrushPaint: '🖌 블러', btnBrushErase: '🧽 포커스', btnBrushClear: '지우기',
      navEditor: '씬 에디터', navPlaylists: '재생목록', navSettings: '설정', navUpdates: '새로운 기능',
      updTabTitle: 'AuraWall 업데이트 내역', updTabSub: '모든 업데이트, 버그 수정 및 새로운 기능 기록.',
      peekBtn: '미리보기', peekHint: '깔끔한 미리보기 — 놓으면 UI로 복귀', hintPeek: '미리보기', hintCmd: '명령',
      importBtn: '+ 가져오기', btnApply: '배경화면 적용', btnReset: '초기화', btnSnapshot: '스냅샷', btnFile: '파일',
      btnAiUpscale: '✨ AI 업스케일', aiModelAnime: '애니 / 아트 (AI)', aiModelPhoto: '사진 / 실사 (AI)', aiDlEngine: 'AI 엔진 다운로드 중', aiUpscaling: 'AI 업스케일 중...', aiDoneToast: '저장 완료:',
      btnDelete: '삭제', lblSceneParams: '씬 파라미터', inspEmpty: '라이브러리에서 배경화면을 선택해 설정하세요', inspNoParams: '이 배경화면에는 사용자 지정 옵션이 없습니다.',
      sortDefault: '기본순', sortCustom: '다운로드 우선', sortFav: '★ 즐겨찾기 우선', sortName: '이름순 (A–Z)', sortNameDesc: '이름 역순 (Z–A)', sortType: '카테고리순', sortSize: '파일 크기순',
      siteMoe: '애니, 사이버펑크, 4K MP4 라이브 배경', siteMotion: '추상, 게임, 네온, 풍경 MP4', siteMylive: '무료 비디오 배경화면 대규모 컬렉션',
      siteHut: '인기 HD/4K 라이브 배경', sitePexels: '워터마크 없는 4K 시네마틱 영상', sitePixabay: '자연, 우주 및 배경 루프 영상',
      secPerf: '성능 및 자동화', lblFullscreen: '전체 화면 앱/게임 실행 시',
      optFsPause: '일시 중지 (GPU/CPU 절약)', optFsMute: '음소거만', optFsNone: '유지',
      lblFps: 'FPS 제한', lblPauseMax: '최대화 창에서도 일시 중지',
      lblPauseBattery: '배터리 사용 및 화면 잠금 시 일시 중지',
      secAudio: '오디오 (WASAPI) 및 모니터', lblAudioEnable: '시스템 오디오 캡처',
      lblAudioSens: '오디오 감도', lblSpanMonitors: '모든 모니터에 복제',
      ambSoundLbl: '배경 앰비언트 사운드 (WebAudio)', ambOff: '꺼짐', ambRain: '부드러운 빗소리', ambBrown: '집중 브라운 노이즈', ambSpace: '우주 드론', ambVolLbl: '앰비언트 볼륨',
      secSystem: '시스템 및 언어', lblLanguage: '인터페이스 언어', themeDynamic: '✦ 배경화면 자동 색상 (Dynamic)',
      idleTitle: '화면 보호기 (Idle Cinema)', idle3: '3분 후', idle5: '5분 후', idle10: '10분 후', idle15: '15분 후', idle30: '30분 후',
      lblAutostart: 'Windows 시작 시 자동 실행', lblMinimized: '트레이로 최소화 시작',
      stabHibernate: 'UI 절전 모드 (트레이 시 0 MB)', btnTrimRam: 'RAM 정리', btnSaveSettings: '설정 저장',
      secUpdater: '앱 업데이트', updHint: '업데이트를 확인하거나 원클릭으로 업데이트하세요.',
      lblUpdateSource: '프로젝트 폴더', lblUpdateUrl: '매니페스트 URL',
      btnCheckUpd: '업데이트 확인', btnLocalUpd: '원클릭 업데이트 및 재시작', btnRemoteUpd: '다운로드',
      catTitle: '웹사이트에서 배경화면 원클릭 설치', catDesc: '내장 브라우저에서 Download를 클릭하면 자동 적용됩니다.', catOpenBtn: '사이트 열기',
      wsSearchPh: '모든 사이트에서 라이브 배경화면 검색 (anime, cyberpunk, space)...', wsSearchBtn: '검색', wsAllSites: '모든 사이트', wsTypeLive: '라이브 배경화면 (비디오)', wsTypeStatic: '일반 배경화면 (사진)', wsTypeAll: '모두 보기', wsDownloadBtn: '다운로드', wsDownloading: '다운로드 중', wsInstalled: '설치됨', wsEmpty: '결과가 없습니다. 다른 키워드(anime, space, neon)를 입력해 보세요.', wsQualAll: '화질: 자동 (최고)', wsQualEco: 'Eco / Lite (빠름)',
      clkTitle: '시계 오버레이 스튜디오', clkEnable: '모든 배경화면 위에 시계 표시',
      clkStyleLbl: '스타일', clkStyleGlass: '글래스 카드 (Glass HUD)', clkStyleNeon: '네온 사이버펑크', clkStyleMin: '미니멀 (테두리 없음)', clkStylePoster: '대형 포스터',
      clkFontLbl: '글꼴', clkPosLbl: '화면 위치', posCenter: '중앙', posTopCenter: '상단 중앙', posBotCenter: '하단 중앙', posBotLeft: '좌측 하단', posBotRight: '우측 하단', posTopLeft: '좌측 상단', posTopRight: '우측 상단',
      clkSizeLbl: '글꼴 크기', clkGlowLbl: '발광 강도', opacityLbl: '불투명도', scaleLbl: '크기 비율', clkTextColLbl: '숫자 색상', clkGlowColLbl: '네온 색상',
      clk24h: '24시간 형식', clkSec: '초 표시', clkDate: '날짜 표시', clkGlassBg: '유리 배경 (블러)', clkGreetToggle: '시계 아래 인사말',
      clkGreetLbl: '사용자 텍스트 (비워두면 시간대별 자동 인사)', clkGreetPh: '예: WELCOME BACK 또는 닉네임...',
      visTitle: '범용 오디오 비주얼라이저 (WASAPI)', visEnable: '모든 배경화면 위에 오디오 비주얼라이저 표시', visStyleLbl: '비주얼라이저 스타일',
      visBars: '미러 막대 (하단)', visWave: '네온 웨이브 (하단)', visRing: '오비탈 링 (중앙)', visHeightLbl: '진폭 높이', visColorLbl: '비주얼라이저 색상',
      curTitle: '인터랙티브 커서 효과', curEffectLbl: '바탕화면 커서 효과', curNone: '꺼짐', curSparks: '얼음 스파크', curComet: '네온 혜성', curRipples: '물결 파동', curClickwave: '클릭 충격파', curColorLbl: '효과 색상',
      sysHudTitle: '시스템 HUD 모니터 (CPU / RAM)', sysHudEnable: '바탕화면에 CPU 및 RAM 위젯 표시', sysHudPosLbl: '시스템 HUD 위치',
      dimTitle: '스마트 야간 어둡게 (Night Dimmer)', dimStrengthLbl: '배경 어둡기', dimAutoNight: '야간 자동 어둡게 (22:00 – 07:00)', dimWarmFilter: '따뜻한 야간 필터 (Eye Care)',
      npTitle: '재생 중 (Now Playing + 트랙 제어)', npSrcDefault: '미디어 플레이어', npNoTrack: '재생 중인 트랙 없음 (Spotify / YT Music 실행)', npEnable: '바탕화면에 재생 중 위젯 표시', npShowEq: '라이브 미니 이퀄라이저', npShowSrc: '소스 표시 (Spotify / YT)',
      npPosLbl: '음악 위젯 위치', npStyleGlass: '글래스 카드', npStyleNeon: '네온 테두리', npStylePill: '컴팩트 캡슐',
      textColLbl: '텍스트 색상', accentColLbl: '강조 / 테두리 색상', freeXLbl: '자유 위치 X', freeYLbl: '자유 위치 Y', autoVal: '자동',
      npDragHint: '팁: 바탕화면에서 위젯을 마우스로 드래그해 이동하고 ⏮ ⏯ ⏭ 버튼으로 트랙을 바꿀 수 있습니다!',
      wthTitle: '바탕화면 실시간 날씨 (Weather HUD)', wthEnable: '바탕화면에 실시간 날씨 표시', wthShowDet: '풍속 및 습도 (카드 스타일)', wthRefreshBtn: '날씨 새로고침',
      wthCityLbl: '도시 (비워두면 자동 감지)', wthCityPh: '예: Seoul, Busan, Tokyo...', wthPosLbl: '날씨 위젯 위치', wthStyleLbl: '날씨 위젯 스타일', wthStylePill: '글래스 캡슐', wthStyleCard: '풍속/습도 카드', wthUnitLbl: '온도 단위', wthUnitC: '섭씨 (°C)', wthUnitF: '화씨 (°F)',
      edTitlePh: '씬 이름...', edNewTpl: '새 템플릿 (Canvas + Audio)', edPreviewBtn: '미리보기', edCodeBtn: '코드', edSaveBtn: '저장 및 적용',
      plTitle: '자동 슬라이드쇼', plEnable: '타이머 변경 활성화', plNameLbl: '이름', plIntervalLbl: '간격', plShuffleLbl: '셔플', plItemsLbl: '배경화면', plSaveBtn: '저장',
      dnTitle: '낮 / 밤 — 시간대별 자동 전환', dnEnable: '아침과 저녁에 배경화면 자동 변경', dnDayLbl: '낮 배경 (시작 시)', dnNightLbl: '밤 배경 (시작 시)', dnSaveBtn: '일정 저장',
      appRuleTitle: '앱별 스마트 규칙 (Per-App Rules)', appRuleDesc: '지정 앱 (spotify, code, discord)을 열면 해당 배경화면으로 자동 전환됩니다.', appRuleProcLbl: '프로세스 이름 (.exe 제외)', appRuleProcPh: 'spotify, code, discord...', appRuleWpLbl: '이 앱의 배경화면', appRuleAddBtn: '+ 규칙 추가',
      profTitle: '원클릭 빠른 프로필', profGamingSub: '게임 중 일시정지 · 30 FPS · 부하 0%', profFocusSub: '글래스 시계 · 30 FPS · 부드러운 전환', profCinemaSub: '60 FPS · 시네마틱 전환 · 깔끔한 화면', profPartySub: '60 FPS · WASAPI 비주얼라이저 · 스파크',
      ctxApply: '배경화면 적용', ctxFav: '즐겨찾기', ctxRename: '이름 바꾸기', ctxReset: '파라미터 초기화', ctxReveal: '탐색기에서 보기', ctxDelete: '삭제',
      dropTitle: '파일을 놓아 가져오기', urlModalTitle: '웹페이지를 배경화면으로 추가', urlNameLbl: '제목', urlAddrLbl: 'URL 주소', btnCancel: '취소', btnAdd: '추가',
      statusActive: '엔진 활성화됨', maintToolsTitle: '유지 관리, 백업 및 Pro 도구', btnReattach: '레이어 다시 연결', devUpdTitle: '고급 업데이트 경로 (Dev)', libEmpty: '필터와 일치하는 배경화면이 없습니다', libResetFilter: '필터 초기화',
      cmdPh: '배경화면 또는 명령 검색 (일시정지, 60 fps, 시계)...', changelogTitle: 'AuraWall Studio — 새로운 기능', btnOk: '확인',
      searchPh: '배경화면, 셰이더 검색...', statusActive: '엔진 실행 중', statusPaused: '일시 중지됨', allMonitors: '모든 모니터',
      lblUiTheme: '강조 테마', lblTransition: '배경화면 전환 애니메이션',
      optTrCin: '✦ 시네마틱', optTrIris: '◎ 원형 확장', optTrSweep: '➔ 라이트 스윕', optTrFade: '◌ 부드러운 페이드', optTrNone: '✕ 애니메이션 없음',
      lblGlobalHotkeys: '전역 단축키: Ctrl+Alt+P 일시정지 · M 음소거 · N 다음 · R 랜덤',
      btnExportBackup: '백업 내보내기', btnImportBackup: '복원', btnImportFolder: '폴더 가져오기',
      btnPruneMissing: '깨진 항목 제거', btnClearCache: '캐시 비우기', btnShortcuts: '바로가기 만들기', btnOpenDataDir: '데이터 폴더',
      lblAutoUpdate: '시작 시 GitHub 업데이트 자동 다운로드 및 설치',
      toastTheme: '테마가 업데이트되었습니다', toastTransition: '전환 애니메이션이 업데이트되었습니다',
      toastSaved: '설정이 저장되었습니다', toastApplied: '배경화면이 적용되었습니다'
    }
  };

  function curLang() {
    return (appState && appState.Settings && appState.Settings.Language) || 'ru';
  }
  function getLangDict() {
    var code = curLang();
    return I18N[code] || I18N.ru;
  }
  function tPresetTitle(wp) {
    return window.AURA_I18N_EXTRA ? window.AURA_I18N_EXTRA.presetTitle(wp, curLang()) : ((wp && wp.Title) || '');
  }
  function tPresetDesc(wp) {
    return window.AURA_I18N_EXTRA ? window.AURA_I18N_EXTRA.presetDesc(wp, curLang()) : ((wp && wp.Description) || '');
  }
  function tParam(lbl) {
    return window.AURA_I18N_EXTRA ? window.AURA_I18N_EXTRA.param(lbl, curLang()) : lbl;
  }

  var UI_THEMES = {
    violet: {
      primary: '#8B5CF6', secondary: '#38BDF8',
      primaryRgb: '139, 92, 246', secondaryRgb: '56, 189, 248', rimRgb: '175, 160, 255',
      bgVoid: '#080712', surfaceGlass: 'rgba(12, 10, 26, 0.92)', surfaceTopbar: 'rgba(12, 10, 26, 0.95)',
      surfaceInspector: 'rgba(12, 10, 26, 0.94)', surfaceRecessed: '#17142B',
      surfaceCard: 'rgba(23, 20, 43, 0.92)', surfaceHover: '#231E41',
      textSecondary: '#B5B0D1', textMuted: '#9E9BBD'
    },
    ice: {
      primary: '#38BDF8', secondary: '#67E8F9',
      primaryRgb: '56, 189, 248', secondaryRgb: '103, 232, 249', rimRgb: '125, 211, 252',
      bgVoid: '#050B12', surfaceGlass: 'rgba(7, 16, 28, 0.92)', surfaceTopbar: 'rgba(7, 16, 28, 0.95)',
      surfaceInspector: 'rgba(7, 16, 28, 0.94)', surfaceRecessed: '#0F1F32',
      surfaceCard: 'rgba(15, 31, 50, 0.92)', surfaceHover: '#172F4A',
      textSecondary: '#BAD6E8', textMuted: '#94B4CC'
    },
    magenta: {
      primary: '#E879F9', secondary: '#818CF8',
      primaryRgb: '232, 121, 249', secondaryRgb: '129, 140, 248', rimRgb: '240, 171, 252',
      bgVoid: '#0D0612', surfaceGlass: 'rgba(18, 8, 27, 0.92)', surfaceTopbar: 'rgba(18, 8, 27, 0.95)',
      surfaceInspector: 'rgba(18, 8, 27, 0.94)', surfaceRecessed: '#251333',
      surfaceCard: 'rgba(37, 19, 51, 0.92)', surfaceHover: '#361C4A',
      textSecondary: '#D6BAE0', textMuted: '#BA9DC7'
    },
    emerald: {
      primary: '#10B981', secondary: '#5EEAD4',
      primaryRgb: '16, 185, 129', secondaryRgb: '94, 234, 212', rimRgb: '110, 231, 183',
      bgVoid: '#040D0B', surfaceGlass: 'rgba(6, 19, 16, 0.92)', surfaceTopbar: 'rgba(6, 19, 16, 0.95)',
      surfaceInspector: 'rgba(6, 19, 16, 0.94)', surfaceRecessed: '#0E2922',
      surfaceCard: 'rgba(14, 41, 34, 0.92)', surfaceHover: '#163D33',
      textSecondary: '#B0D6CC', textMuted: '#8FBAB0'
    },
    amber: {
      primary: '#F59E0B', secondary: '#FDE047',
      primaryRgb: '245, 158, 11', secondaryRgb: '253, 224, 71', rimRgb: '252, 211, 77',
      bgVoid: '#0E0904', surfaceGlass: 'rgba(19, 12, 5, 0.92)', surfaceTopbar: 'rgba(19, 12, 5, 0.95)',
      surfaceInspector: 'rgba(19, 12, 5, 0.94)', surfaceRecessed: '#291B0C',
      surfaceCard: 'rgba(41, 27, 12, 0.92)', surfaceHover: '#3D2812',
      textSecondary: '#DECAAE', textMuted: '#C7B08E'
    },
    crimson: {
      primary: '#F43F5E', secondary: '#FB923C',
      primaryRgb: '244, 63, 94', secondaryRgb: '251, 146, 60', rimRgb: '253, 164, 175',
      bgVoid: '#0F0508', surfaceGlass: 'rgba(21, 7, 11, 0.92)', surfaceTopbar: 'rgba(21, 7, 11, 0.95)',
      surfaceInspector: 'rgba(21, 7, 11, 0.94)', surfaceRecessed: '#2E111B',
      surfaceCard: 'rgba(46, 17, 27, 0.92)', surfaceHover: '#441928',
      textSecondary: '#E2B8C2', textMuted: '#C796A2'
    },
    silver: {
      primary: '#E2E8F0', secondary: '#94A3B8',
      primaryRgb: '226, 232, 240', secondaryRgb: '148, 163, 184', rimRgb: '203, 213, 225',
      bgVoid: '#08090C', surfaceGlass: 'rgba(12, 14, 18, 0.92)', surfaceTopbar: 'rgba(12, 14, 18, 0.95)',
      surfaceInspector: 'rgba(12, 14, 18, 0.94)', surfaceRecessed: '#1B1E26',
      surfaceCard: 'rgba(27, 30, 38, 0.92)', surfaceHover: '#282C38',
      textSecondary: '#C6CCD6', textMuted: '#9CA3AF'
    }
  };

  var _lastAppliedThemeSig = '';

  function hexToRgbTriplet(hex) {
    hex = (hex || '#8B5CF6').replace('#', '');
    if (hex.length !== 6) return '139, 92, 246';
    var n = parseInt(hex, 16);
    return ((n >> 16) & 255) + ', ' + ((n >> 8) & 255) + ', ' + (n & 255);
  }

  function hexToRgba(hex, alpha) {
    return 'rgba(' + hexToRgbTriplet(hex) + ',' + alpha + ')';
  }

  function applyUiTheme(key, serverPalette) {
    var k = (key || 'violet').toLowerCase();
    var t = serverPalette && serverPalette.primary ? serverPalette : (UI_THEMES[k] || null);
    if (!t && k === 'dynamic') {
      var activeId = (appState && appState.Settings && appState.Settings.MonitorWallpapers && appState.Settings.MonitorWallpapers['0']) || selectedWpId;
      var activeWp = appState && appState.Library ? appState.Library.find(function (x) { return x.Id === activeId; }) : null;
      var c1 = (activeWp && activeWp.AccentColor) || '#8B5CF6';
      var rgb1 = hexToRgbTriplet(c1);
      t = Object.assign({}, UI_THEMES.violet, {
        primary: c1, secondary: '#E2E8F0',
        primaryRgb: rgb1, secondaryRgb: '226, 232, 240', rimRgb: rgb1
      });
    }
    if (!t) t = UI_THEMES.violet;

    var sig = (t.primary || '') + '|' + (t.secondary || '') + '|' + (t.bgVoid || '');
    if (sig === _lastAppliedThemeSig) return;
    _lastAppliedThemeSig = sig;

    var root = document.documentElement.style;
    root.setProperty('--bg-void', t.bgVoid);
    root.setProperty('--surface-glass', t.surfaceGlass);
    root.setProperty('--surface-topbar', t.surfaceTopbar);
    root.setProperty('--surface-inspector', t.surfaceInspector);
    root.setProperty('--surface-recessed', t.surfaceRecessed);
    root.setProperty('--surface-card', t.surfaceCard);
    root.setProperty('--surface-hover', t.surfaceHover);

    root.setProperty('--accent-violet', t.primary);
    root.setProperty('--accent-cyan', t.secondary);
    root.setProperty('--accent-1-rgb', t.primaryRgb);
    root.setProperty('--accent-2-rgb', t.secondaryRgb);
    root.setProperty('--rim-rgb', t.rimRgb);

    root.setProperty('--text-secondary', t.textSecondary);
    root.setProperty('--text-muted', t.textMuted);

    root.setProperty('--neon-violet', t.primary);
    root.setProperty('--neon-cyan', t.secondary);
    root.setProperty('--neon-blue', t.secondary);
    root.setProperty('--grad-accent', 'linear-gradient(135deg, ' + t.primary + ' 0%, ' + t.secondary + ' 100%)');
    root.setProperty('--grad-accent-soft', 'linear-gradient(135deg, rgba(' + t.primaryRgb + ', 0.24), rgba(' + t.secondaryRgb + ', 0.18))');
    root.setProperty('--grad-prism', 'linear-gradient(135deg, ' + t.primary + ' 0%, ' + t.secondary + ' 100%)');
    root.setProperty('--grad-prism-soft', 'linear-gradient(135deg, rgba(' + t.primaryRgb + ', 0.24), rgba(' + t.secondaryRgb + ', 0.18))');
    document.documentElement.setAttribute('data-aura-theme', k);
  }

  var CHANGELOG_I18N = {
    uk: [
      { ver: 'BETA 0.7.0', latest: true, tags: [['NEW', 'tag-new'], ['UI', 'tag-ui'], ['FIX', 'tag-fix']], items: [
        ['Повне меню «Пуск» і клавіша Win:', 'знаходить усі програми Windows включно з Microsoft Store / UWP (ChatGPT, Clipchamp, WhatsApp тощо), відкривається по клавіші Win із плавним каскадом іконок.'],
        ['Живий звук, пристрої та миттєвий плеєр:', 'реальне керування гучністю й мікрофоном, прокручуваний список динаміків і мікрофонів, вибір активного плеєра та миттєвий Play/Pause без затримки.'],
        ['Пряме перемикання функцій та робоча область:', 'Wi-Fi, Bluetooth, Точка доступу, HDR, Темний режим і Нічне світло перемикаються в 1 клік; розгорнуті вікна більше не заходять під верхню панель, а док плавно ховається й виїжджає від курсора.'],
        ['Оновлений дизайн і плавні анімації:', 'перероблено списки відкритих вікон, кастомні темні скролбари, плавне закриття всіх меню та морфінг індикаторів дока.']
      ]},
      { ver: 'BETA 0.6.1', tags: [['UI', 'tag-ui'], ['PERF', 'tag-engine']], items: [
        ['Скляний Dock і 3 острови Top Bar (Per-Pixel Alpha):', 'плавна 60 FPS фізика розсування й відскоку іконок, чіткі 256×256 системні іконки, власне меню «Пуск», Bento Control Center із живим повзунком гучності, календарем та перемикачем вікон.'],
        ['Гнучке налаштування скла та оптимізація:', 'регулювання прозорості, заокруглення, сили світіння (Glow), акцентного кольору оболонки та автоматичне приховування панелі завдань Windows 11.']
      ]},
      { ver: 'BETA 0.6.0', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Модуль «Робочий стіл OS» (Fences + Seelen UI + TWM):', 'розумні контейнери й портали папок на робочому столі з автосортуванням, згортанням та Quick Hide (Ctrl+Alt+H), Fancy Dock із фізичним збільшенням, верхня статус-панель, тайлінг вікон (Ctrl+Alt+T) та експорт/імпорт .auradesk.'],
        ['Вибірковий блюр обоїв (Selective Focus & Blur):', 'режими Tilt-Shift, лінійний градієнт, розумний фокус, Боке та інтерактивний пензель маски прямо у правій панелі.'],
        ['Калькулятор і конвертер у Ctrl+K:', 'миттєві обчислення та переведення одиниць (px→rem, °C→°F, GB→MB) у палітрі команд.']
      ]},
      { ver: 'BETA 0.5.7', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Вибір роздільної здатності для ШІ-апскейлу фото:', 'тепер можна обрати будь-який формат: 1080p, 2K (1440p), Ultrawide 21:9, 4K, 5K або 8K.']
      ]},
      { ver: 'BETA 0.5.6', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Нейромережевий ШІ-апскейл фото-шпалер у 4K (Real-ESRGAN):', 'кнопка «✨ В 4K (ШІ)» у правій панелі для картинок — перетворює 720p/1080p в чесний чіткий 4K-файл із режимами Аніме/Арт та Фото/Реалізм і одразу зберігає в бібліотеку.']
      ]},
      { ver: 'BETA 0.5.5', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Посилений GPU Апскейл із помітною чіткістю:', 'покращено алгоритм деталей (мульти-масштабний WebGL + GPU-резерв для локальних відео), тепер різниця при ввімкненні чітко помітна одразу.']
      ]},
      { ver: 'BETA 0.5.4', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['GPU Апскейл шпалер (AMD CAS + Ультра Аніме):', 'нова настройка у правій панелі для відео та фото шпалер — реально підвищує чіткість 720p/1080p без ореолів і мила прямо на відеокарті в 60 FPS.']
      ]},
      { ver: 'BETA 0.5.3', tags: [['FIX', 'tag-fix'], ['UI', 'tag-ui']], items: [
        ['Миттєвий відгук і анімація плеєра:', 'прибрано затримку при паузі й перемиканні треків, додано плавну анімацію кнопки ▶/⏸, еквалайзера та зміни назви треку (зокрема для YouTube).']
      ]},
      { ver: 'BETA 0.5.2', tags: [['PERF', 'tag-engine']], items: [
        ['Миттєвий магазин і плавніші налаштування:', 'кешування сторінок магазину (повернення до розділу відкривається миттєво), відсутність затримок при русі повзунків та менше фонове навантаження на систему.']
      ]},
      { ver: 'BETA 0.5.1', tags: [['FIX', 'tag-fix']], items: [
        ['Кнопки плеєра на робочому столі:', 'виправлено перемикання треків (⏮ ⏯ ⏭) та перетягування віджетів музики й погоди.']
      ]},
      { ver: 'BETA 0.5.0', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Оптимізація 60 FPS для 4K-відео:', 'шпалери стали плавнішими та менше навантажують відеокарту й процесор.'],
        ['3D-паралакс:', 'виправлено ефект 3D-нахилу від курсора на відео та фото шпалерах.']
      ]},
      { ver: 'BETA 0.4.9', tags: [['FIX', 'tag-fix'], ['STORE', 'tag-engine']], items: [
        ['Фільтри тем у магазині:', 'категорії Cars, Anime, Cyberpunk, Space та інші тепер показують саме потрібні шпалери, додано Games, Abstract, Lo-Fi і Pixel Art.'],
        ['Більше вибору:', 'у 2 рази більше шпалер на кожній сторінці та повноцінна робота Wallhaven 4K і Ultrawide 21:9.']
      ]},
      { ver: 'BETA 0.4.6', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Живі та звичайні шпалери окремо:', 'у магазині й бібліотеці тепер можна окремо дивитися відео-шпалери та фото.'],
        ['Справжнє 4K-відео та сортування:', 'виправлено скачування живих 4K-шпалер, точний фільтр роздільної здатності та 7 режимів сортування у бібліотеці.']
      ]},
      { ver: 'BETA 0.4.0', tags: [['NEW', 'tag-new'], ['STORE', 'tag-engine']], items: [
        ['Вбудований магазин шпалер:', 'завантаження живих і 4K-шпалер з 6 сайтів в одному місці з вибором якості, превʼю та перемиканням сторінок.']
      ]},
      { ver: 'BETA 0.3.1', tags: [['UI', 'tag-ui']], items: [
        ['Повний переклад на 10 мов:', 'перекладено інтерфейс, усі вбудовані шпалери, параметри, погоду та годинник на робочому столі.']
      ]},
      { ver: 'BETA 0.2.2', tags: [['NEW', 'tag-new']], items: [
        ['Підтримка 3+ моніторів:', 'коректна робота на кількох екранах із різною роздільною здатністю та панель швидкого вибору монітора.'],
        ['Режим «Перегляд»:', 'виправлено швидкий перегляд робочого столу після розгортання вікна.']
      ]},
      { ver: 'BETA 0.1.0', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Керування музикою на робочому столі:', 'кнопки ⏮ ⏯ ⏭, вільне перетягування віджетів музики й погоди та вибір їх кольорів.'],
        ['Зручне вікно:', 'вільне переміщення, зміна розміру за будь-який край та плавне розгортання на весь екран.'],
        ['Ефекти курсора:', 'іскри, комета, брижа та хвилі кліку тепер працюють поверх відео й фото шпалер.']
      ]},
      { ver: 'EARLY ALPHA', tags: [['CORE', 'tag-engine']], items: [
        ['Базові можливості:', '28 інтерактивних сцен, годинник, погода, монітор CPU/RAM, автопауза в іграх, плейлисти та автооновлення.']
      ]}
    ],
    ru: [
      { ver: 'BETA 0.7.0', latest: true, tags: [['NEW', 'tag-new'], ['UI', 'tag-ui'], ['FIX', 'tag-fix']], items: [
        ['Полное меню «Пуск» и клавиша Win:', 'находит все программы Windows, включая Microsoft Store / UWP (ChatGPT, Clipchamp, WhatsApp и др.), открывается по клавише Win с плавным каскадом иконок.'],
        ['Живой звук, устройства и мгновенный плеер:', 'реальная регулировка громкости и микрофона, прокручиваемый список колонок и микрофонов, выбор активного плеера и мгновенный Play/Pause без задержки.'],
        ['Прямое переключение функций и рабочая область:', 'Wi-Fi, Bluetooth, Точка доступа, HDR, Тёмный режим и Ночной свет переключаются в 1 клик; развёрнутые окна больше не заходят под верхнюю панель, а док плавно скрывается и выезжает от курсора.'],
        ['Обновлённый дизайн и плавные анимации:', 'переработаны списки открытых окон, кастомные тёмные скроллбары, плавное закрытие всех меню и морфинг индикаторов дока.']
      ]},
      { ver: 'BETA 0.6.1', tags: [['UI', 'tag-ui'], ['PERF', 'tag-engine']], items: [
        ['Стеклянный Dock и 3 острова Top Bar (Per-Pixel Alpha):', 'плавная 60 FPS физика раздвигания и отскока иконок, чёткие 256×256 системные иконки, собственное меню «Пуск», Bento Control Center с ползунком громкости, календарём и переключателем окон.'],
        ['Гибкая настройка стекла и оптимизация:', 'регулировка прозрачности, скругления, силы свечения (Glow), акцентного цвета оболочки и автоматическое скрытие панели задач Windows 11.']
      ]},
      { ver: 'BETA 0.6.0', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Модуль «Рабочий стол OS» (Fences + Seelen UI + TWM):', 'умные контейнеры и порталы папок на рабочем столе с автосортировкой, сворачиванием и Quick Hide (Ctrl+Alt+H), Fancy Dock с физическим увеличением, верхняя статус-панель, тайлинг окон (Ctrl+Alt+T) и экспорт/импорт .auradesk.'],
        ['Выборочный блюр обоев (Selective Focus & Blur):', 'режимы Tilt-Shift, линейный градиент, умный фокус, Боке и интерактивная кисть маски прямо в правой панели.'],
        ['Калькулятор и конвертер в Ctrl+K:', 'мгновенные вычисления и перевод единиц (px→rem, °C→°F, GB→MB) в палитре команд.']
      ]},
      { ver: 'BETA 0.5.7', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Выбор разрешения для ИИ-апскейла фото:', 'теперь можно выбрать любой формат: 1080p, 2K (1440p), Ultrawide 21:9, 4K, 5K или 8K.']
      ]},
      { ver: 'BETA 0.5.6', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Нейросетевой ИИ-апскейл фото-обоев в 4K (Real-ESRGAN):', 'кнопка «✨ В 4K (ИИ)» в правой панели для картинок — пересчитывает 720p/1080p в настоящий чёткий 4K-файл с режимами Аниме/Арт и Фото/Реализм и сразу добавляет в библиотеку.']
      ]},
      { ver: 'BETA 0.5.5', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Усиленный GPU Апскейл с заметной чёткостью:', 'улучшен алгоритм прорисовки деталей (мульти-масштабный WebGL + GPU-резерв для локальных видео), теперь разница при включении чётко видна сразу.']
      ]},
      { ver: 'BETA 0.5.4', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['GPU Апскейл обоев (AMD CAS + Ультра Аниме):', 'новая настройка в правой панели для видео и фото обоев — реально повышает чёткость 720p/1080p без ореолов и мыла прямо на видеокарте в 60 FPS.']
      ]},
      { ver: 'BETA 0.5.3', tags: [['FIX', 'tag-fix'], ['UI', 'tag-ui']], items: [
        ['Мгновенный отклик и анимация плеера:', 'убрана задержка при паузе и переключении треков, добавлена плавная анимация кнопки ▶/⏸, эквалайзера и смены названия трека (включая YouTube).']
      ]},
      { ver: 'BETA 0.5.2', tags: [['PERF', 'tag-engine']], items: [
        ['Мгновенный магазин и плавные настройки:', 'кэширование страниц магазина (возврат в раздел открывается мгновенно), плавная работа ползунков без задержек и ещё меньшая фоновая нагрузка на ПК.']
      ]},
      { ver: 'BETA 0.5.1', tags: [['FIX', 'tag-fix']], items: [
        ['Кнопки плеера на рабочем столе:', 'исправлено переключение треков (⏮ ⏯ ⏭) и перетаскивание виджетов музыки и погоды.']
      ]},
      { ver: 'BETA 0.5.0', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Оптимизация 60 FPS для 4K-видео:', 'обои стали плавнее и меньше нагружают видеокарту и процессор.'],
        ['3D-параллакс:', 'исправлен эффект 3D-наклона от курсора на видео и фото обоях.']
      ]},
      { ver: 'BETA 0.4.9', tags: [['FIX', 'tag-fix'], ['STORE', 'tag-engine']], items: [
        ['Фильтры тем в магазине:', 'категории Cars, Anime, Cyberpunk, Space и другие теперь показывают именно нужные обои, добавлены Games, Abstract, Lo-Fi и Pixel Art.'],
        ['Больше выбора:', 'в 2 раза больше обоев на каждой странице и полноценная работа Wallhaven 4K и Ultrawide 21:9.']
      ]},
      { ver: 'BETA 0.4.6', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Живые и обычные обои отдельно:', 'в магазине и библиотеке теперь можно отдельно смотреть видео-обои и фото.'],
        ['Настоящее 4K-видео и сортировка:', 'исправлено скачивание живых 4K-обоев, точный фильтр разрешения и 7 режимов сортировки в библиотеке.']
      ]},
      { ver: 'BETA 0.4.0', tags: [['NEW', 'tag-new'], ['STORE', 'tag-engine']], items: [
        ['Встроенный магазин обоев:', 'скачивание живых и 4K-обоев с 6 сайтов в одном месте с выбором качества, превью и листалкой страниц.']
      ]},
      { ver: 'BETA 0.3.1', tags: [['UI', 'tag-ui']], items: [
        ['Полный перевод на 10 языков:', 'переведены интерфейс, все встроенные обои, параметры, погода и часы на рабочем столе.']
      ]},
      { ver: 'BETA 0.2.2', tags: [['NEW', 'tag-new']], items: [
        ['Поддержка 3+ мониторов:', 'корректная работа на нескольких экранах с разным разрешением и панель быстрого выбора монитора.'],
        ['Режим «Просмотр»:', 'исправлен быстрый просмотр рабочего стола после разворачивания окна.']
      ]},
      { ver: 'BETA 0.1.0', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Управление музыкой на рабочем столе:', 'кнопки ⏮ ⏯ ⏭, свободное перетаскивание виджетов музыки и погоды и настройка их цветов.'],
        ['Удобное окно:', 'свободное перемещение, изменение размера за любой край и плавное разворачивание на весь экран.'],
        ['Эффекты курсора:', 'искры, комета, рябь и волны клика теперь работают поверх видео и фото обоев.']
      ]},
      { ver: 'EARLY ALPHA', tags: [['CORE', 'tag-engine']], items: [
        ['Базовые возможности:', '28 интерактивных сцен, часы, погода, монитор CPU/RAM, автопауза в играх, плейлисты и автообновления.']
      ]}
    ],
    en: [
      { ver: 'BETA 0.7.0', latest: true, tags: [['NEW', 'tag-new'], ['UI', 'tag-ui'], ['FIX', 'tag-fix']], items: [
        ['Full Start Menu & Win Key Launch:', 'indexes all Windows apps including Microsoft Store / UWP (ChatGPT, Clipchamp, WhatsApp, etc.), opens via the Win key with smooth staggered tile animations.'],
        ['Live Audio, Device Scroll & Instant Media:', 'real-time volume & mic sliders, scrollable output/input device switcher, active media player selector, and zero-lag Optimistic Play/Pause.'],
        ['Direct Quick Toggles & Window Clearance:', '1-click toggles for Wi-Fi, Bluetooth, Hotspot, HDR, Dark Mode, and Night Light; maximized windows stay cleanly below the Top Bar while the Dock smoothly auto-hides and reveals on hover.'],
        ['Refined UI & Fluid Motion:', 'redesigned open windows list, sleek dark scrollbars, smooth enter/exit transitions on all popups, and morphing Dock indicators.']
      ]},
      { ver: 'BETA 0.6.1', tags: [['UI', 'tag-ui'], ['PERF', 'tag-engine']], items: [
        ['Per-Pixel Alpha Glass Dock & 3-Island Top Bar:', 'silky 60 FPS neighbor-pushing & click-bounce physics, crisp 256×256 system icons, custom glass Start Menu, and Bento Control Center with volume slider, calendar, and window switcher.'],
        ['Flexible Glass Styling & Optimization:', 'live sliders for opacity, corner radius, outer glow, shell accent color, and automatic Windows 11 taskbar replacement.']
      ]},
      { ver: 'BETA 0.6.0', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Desktop OS Module (Fences + Seelen UI + TWM):', 'smart desktop containers & live folder portals with auto-sorting, roll-up, and Quick Hide (Ctrl+Alt+H), Mac-style Fancy Dock, Top Status Bar, Tiling Window Manager (Ctrl+Alt+T), and .auradesk workspace export/import.'],
        ['Selective Focus & Blur:', 'Radial Tilt-Shift, Linear Gradient, Smart Center Focus, Bokeh highlights, and interactive Brush Mask editor right in the Inspector.'],
        ['Built-in Calculator & Converter (Ctrl+K):', 'instant math and unit conversions (px→rem, °C→°F, GB→MB) inside the Command Palette.']
      ]},
      { ver: 'BETA 0.5.7', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Multi-Resolution AI Photo Upscaler:', 'choose any target resolution — 1080p, 2K (1440p), Ultrawide 21:9, 4K, 5K, or 8K.']
      ]},
      { ver: 'BETA 0.5.6', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['AI 4K Photo Upscaler (Real-ESRGAN):', 'new "✨ AI 4K" button in the Inspector for photo wallpapers — turns 720p/1080p into crisp native 4K (Anime/Art & Photo/Realism) and saves directly to your Library.']
      ]},
      { ver: 'BETA 0.5.5', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Stronger, Visibly Crisper GPU Upscaler:', 'upgraded multi-scale detail shader with zero-taint GPU fallback for local videos so the sharpness boost is immediately noticeable.']
      ]},
      { ver: 'BETA 0.5.4', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Real-Time GPU Upscaler (AMD CAS & Ultra Anime):', 'new setting in the Inspector for video and photo wallpapers that sharpens 720p/1080p details on the GPU at 60 FPS without halos.']
      ]},
      { ver: 'BETA 0.5.3', tags: [['FIX', 'tag-fix'], ['UI', 'tag-ui']], items: [
        ['Instant Player Response & Animations:', 'removed delay on play/pause and track switches, added smooth ▶/⏸ button morph, equalizer pause state, and track-change animation (including YouTube).']
      ]},
      { ver: 'BETA 0.5.2', tags: [['PERF', 'tag-engine']], items: [
        ['Instant Store & Smoother Controls:', 'cached Store pages for instant switching, stutter-free sliders, and lower background CPU/RAM usage.']
      ]},
      { ver: 'BETA 0.5.1', tags: [['FIX', 'tag-fix']], items: [
        ['Desktop Media Controls:', 'fixed track switching (⏮ ⏯ ⏭) and dragging for Now Playing and Weather widgets.']
      ]},
      { ver: 'BETA 0.5.0', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['60 FPS 4K Video Optimization:', 'smoother playback with lower GPU and CPU usage.'],
        ['3D Parallax:', 'fixed mouse-driven 3D tilt effect on video and image wallpapers.']
      ]},
      { ver: 'BETA 0.4.9', tags: [['FIX', 'tag-fix'], ['STORE', 'tag-engine']], items: [
        ['Store Topic Filters:', 'Cars, Anime, Cyberpunk, Space, and other tags now return matching wallpapers, plus new Games, Abstract, Lo-Fi, and Pixel Art topics.'],
        ['More Selection:', '2× more wallpapers per page and full Wallhaven 4K & Ultrawide 21:9 support.']
      ]},
      { ver: 'BETA 0.4.6', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Live & Static Separated:', 'browse live video wallpapers and static photos separately in both Store and Library.'],
        ['True 4K Video & Sorting:', 'fixed live 4K downloads, accurate resolution filtering, and 7 Library sort modes.']
      ]},
      { ver: 'BETA 0.4.0', tags: [['NEW', 'tag-new'], ['STORE', 'tag-engine']], items: [
        ['Built-in Wallpaper Store:', 'download live and 4K wallpapers from 6 sites in one place with quality selection, hover previews, and pagination.']
      ]},
      { ver: 'BETA 0.3.1', tags: [['UI', 'tag-ui']], items: [
        ['Full 10-Language Translation:', 'localized the UI, all built-in wallpapers, settings, and desktop weather/clock widgets.']
      ]},
      { ver: 'BETA 0.2.2', tags: [['NEW', 'tag-new']], items: [
        ['3+ Monitors Support:', 'accurate multi-monitor setup with mixed resolutions and quick monitor switching bar.'],
        ['Peek Mode:', 'fixed Hold-to-Peek preview after maximizing the window.']
      ]},
      { ver: 'BETA 0.1.0', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Desktop Music Controls:', '⏮ ⏯ ⏭ buttons, free widget dragging, and custom colors for Now Playing and Weather.'],
        ['Window Controls:', 'smooth resizing from all edges, easy dragging, and fluid fullscreen maximize animation.'],
        ['Cursor Effects:', 'sparks, comet, ripples, and click shockwaves now work over video and photo wallpapers.']
      ]},
      { ver: 'EARLY ALPHA', tags: [['CORE', 'tag-engine']], items: [
        ['Core Features:', '28 interactive scenes, clock, live weather, CPU/RAM monitor, auto-pause in games, playlists, and auto-updates.']
      ]}
    ],
    pl: [
      { ver: 'BETA 0.7.0', latest: true, tags: [['NEW', 'tag-new'], ['UI', 'tag-ui'], ['FIX', 'tag-fix']], items: [
        ['Pełne menu Start i klawisz Win:', 'indeksuje wszystkie aplikacje Windows w tym Microsoft Store / UWP, otwiera się klawiszem Win z płynną animacją kafelków.'],
        ['Dźwięk, przewijana lista urządzeń i szybki odtwarzacz:', 'działające suwaki głośności i mikrofonu, przewijana lista urządzeń audio, wybór odtwarzacza i natychmiastowe Play/Pause.'],
        ['Bezpośrednie przełączniki i obszar roboczy:', 'Wi-Fi, Bluetooth, Hotspot, HDR, Tryb ciemny i Nocne światło jednym kliknięciem; zmaksymalizowane okna nie chowają się pod górnym paskiem, a dok płynnie się ukrywa.']
      ]},
      { ver: 'BETA 0.6.1', tags: [['UI', 'tag-ui'], ['PERF', 'tag-engine']], items: [
        ['Szklany Dock i 3-wyspowy Top Bar:', 'płynna fizyka 60 FPS, ostre ikony 256×256, własne menu Start oraz Bento Control Center z suwakiem głośności, kalendarzem i przełącznikiem okien.'],
        ['Elastyczne ustawienia szkła:', 'suwaki przezroczystości, zaokrąglenia, poświaty (Glow), koloru akcentu oraz automatyczne ukrywanie paska zadań Windows 11.']
      ]},
      { ver: 'BETA 0.6.0', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Moduł Pulpit OS (Fences + Fancy Dock + Top Bar + TWM):', 'inteligentne kontenery, portale folderów, autosortowanie, ukrywanie (Ctrl+Alt+H), powiększany dok, kafelkowanie okien (Ctrl+Alt+T) i eksport .auradesk.'],
        ['Selektywne rozmycie (Tilt-Shift / Bokeh / Pędzel) i kalkulator w Ctrl+K:', 'ręczne malowanie stref ostrości oraz szybkie obliczenia w palecie poleceń.']
      ]},
      { ver: 'BETA 0.5.7', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Wybór rozdzielczości skalowania AI:', 'dodano obsługę 1080p, 2K (1440p), Ultrawide 21:9, 4K, 5K i 8K.']
      ]},
      { ver: 'BETA 0.5.6', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Skalowanie zdjęć AI do 4K (Real-ESRGAN):', 'przycisk „✨ Do 4K (AI)” dla tapet graficznych (Anime/Art oraz Foto) z automatycznym zapisem do biblioteki.']
      ]},
      { ver: 'BETA 0.5.5', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Mocniejszy i wyraźniejszy GPU Upscale:', 'ulepszony shader detali z rezerwowym filtrem GPU dla lokalnych plików wideo — różnica jest widoczna od razu.']
      ]},
      { ver: 'BETA 0.5.4', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Skalowanie GPU (AMD CAS + Ultra Anime):', 'nowe ustawienie dla tapet wideo i zdjęć wyraźnie poprawiające ostrość 720p/1080p w 60 FPS.']
      ]},
      { ver: 'BETA 0.5.3', tags: [['FIX', 'tag-fix'], ['UI', 'tag-ui']], items: [
        ['Natychmiastowy odtwarzacz i animacje:', 'usunięto opóźnienie pauzy/zmiany utworów oraz dodano płynną animację przycisku ▶/⏸, korektora i tytułu (również na YouTube).']
      ]},
      { ver: 'BETA 0.5.2', tags: [['PERF', 'tag-engine']], items: [
        ['Szybszy sklep i płynniejsze suwaki:', 'pamięć podręczna stron sklepu, brak przycięć podczas regulacji ustawień oraz mniejsze zużycie zasobów w tle.']
      ]},
      { ver: 'BETA 0.5.1', tags: [['FIX', 'tag-fix']], items: [
        ['Odtwarzacz na pulpicie:', 'naprawiono przyciski ⏮ ⏯ ⏭ oraz przeciąganie widżetów muzyki i pogody.']
      ]},
      { ver: 'BETA 0.5.0', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Optymalizacja 60 FPS dla 4K:', 'płynniejsze odtwarzanie i mniejsze obciążenie GPU/CPU oraz naprawiony efekt 3D Parallax.']
      ]},
      { ver: 'BETA 0.4.9', tags: [['FIX', 'tag-fix'], ['STORE', 'tag-engine']], items: [
        ['Filtry tematów i większy wybór:', 'poprawione kategorie (Cars, Anime, Cyberpunk itp.), nowe tagi Games, Abstract, Lo-Fi, Pixel Art, 2× więcej tapet i pełne Wallhaven 4K/Ultrawide.']
      ]},
      { ver: 'BETA 0.4.6', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Żywe i zwykłe osobno:', 'oddzielne sekcje wideo/foto, prawdziwe pobieranie 4K MP4, dokładny filtr rozdzielczości i 7 trybów sortowania.']
      ]},
      { ver: 'BETA 0.4.0', tags: [['NEW', 'tag-new'], ['STORE', 'tag-engine']], items: [
        ['Wbudowany sklep (6 stron) i 10 języków:', 'pobieranie tapet w jednym miejscu z wyborem jakości oraz pełne tłumaczenie aplikacji i widżetów.']
      ]},
      { ver: 'BETA 0.2.2', tags: [['NEW', 'tag-new']], items: [
        ['3+ monitory i Podgląd:', 'obsługa wielu ekranów o różnych rozdzielczościach oraz poprawiony tryb Podglądu po maksymalizacji.']
      ]},
      { ver: 'BETA 0.1.0', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Sterowanie muzyką i efekty kursora:', 'przyciski ⏮ ⏯ ⏭, przeciąganie widżetów, swobodne skalowanie okna oraz efekty kursora na wideo i zdjęciach.']
      ]},
      { ver: 'EARLY ALPHA', tags: [['CORE', 'tag-engine']], items: [
        ['Podstawowe funkcje:', '28 scen, zegar, pogoda, monitor CPU/RAM, autopauza w grach, playlisty i autoaktualizacje.']
      ]}
    ],
    de: [
      { ver: 'BETA 0.7.0', latest: true, tags: [['NEW', 'tag-new'], ['UI', 'tag-ui'], ['FIX', 'tag-fix']], items: [
        ['Vollständiges Startmenü & Win-Taste:', 'findet alle Windows-Apps inkl. Microsoft Store / UWP und öffnet sich per Win-Taste mit flüssiger Kachel-Animation.'],
        ['Echtzeit-Audio, Geräte-Scroll & Sofort-Media:', 'funktionierende Lautstärke-/Mikrofonregler, scrollbare Audiogeräteliste, Player-Auswahl und verzögerungsfreies Play/Pause.'],
        ['Direkte Schnellumschalter & Arbeitsbereich:', '1-Klick-Umschaltung für WLAN, Bluetooth, Hotspot, HDR, Dunkelmodus & Nachtmodus; maximierte Fenster bleiben sauber unter der Top-Leiste, das Dock blendet sich sanft aus.']
      ]},
      { ver: 'BETA 0.6.1', tags: [['UI', 'tag-ui'], ['PERF', 'tag-engine']], items: [
        ['Per-Pixel-Alpha Glas-Dock & 3-Insel-TopBar:', 'flüssige 60-FPS-Physik, scharfe 256×256-Icons, eigenes Startmenü sowie Bento Control Center mit Lautstärkeregler, Kalender und Fensterwechsel.'],
        ['Flexible Glas-Optik & Optimierung:', 'Regler für Deckkraft, Eckenradius, Glow-Intensität, Akzentfarbe und automatisches Ausblenden der Windows-11-Taskleiste.']
      ]},
      { ver: 'BETA 0.6.0', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Desktop-OS-Modul (Fences + Fancy Dock + Top Bar + TWM):', 'smarte Container, Ordner-Portale, Autosortierung, Quick Hide (Ctrl+Alt+H), Mac-Dock, Tiling-Manager (Ctrl+Alt+T) und .auradesk-Export.'],
        ['Selektiver Fokus & Unschärfe + Rechner (Ctrl+K):', 'Tilt-Shift, Bokeh, interaktive Pinsel-Maske und Einheitenrechner in der Befehlspalette.']
      ]},
      { ver: 'BETA 0.5.7', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Auflösungswahl beim KI-Upscaler:', 'jetzt wählbar zwischen 1080p, 2K (1440p), Ultrawide 21:9, 4K, 5K und 8K.']
      ]},
      { ver: 'BETA 0.5.6', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['KI-4K-Upscaler für Foto-Wallpaper (Real-ESRGAN):', 'Schaltfläche „✨ Auf 4K (KI)“ im Inspektor rechnet 720p/1080p-Bilder in echtes 4K um (Anime/Art & Foto).']
      ]},
      { ver: 'BETA 0.5.5', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Stärkerer, deutlich sichtbarer GPU-Upscaler:', 'verbesserter Detail-Shader mit GPU-Fallback für lokale Videos — der Schärfegewinn ist sofort sichtbar.']
      ]},
      { ver: 'BETA 0.5.4', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['GPU-Upscaler (AMD CAS + Ultra Anime):', 'neue Einstellung für Video- und Foto-Wallpaper für deutlich schärfere 720p/1080p-Details bei 60 FPS.']
      ]},
      { ver: 'BETA 0.5.3', tags: [['FIX', 'tag-fix'], ['UI', 'tag-ui']], items: [
        ['Sofortige Player-Reaktion & Animationen:', 'Verzögerung bei Pause/Titelwechsel entfernt, flüssige ▶/⏸-Animation, Equalizer-Pause und Titelwechsel (inkl. YouTube).']
      ]},
      { ver: 'BETA 0.5.2', tags: [['PERF', 'tag-engine']], items: [
        ['Sofortiger Store & flüssigere Regler:', 'Zwischenspeicher für Store-Seiten, verzögerungsfreie Regler und geringere Hintergrundlast.']
      ]},
      { ver: 'BETA 0.5.1', tags: [['FIX', 'tag-fix']], items: [
        ['Desktop-Musiksteuerung:', 'Titelwechsel (⏮ ⏯ ⏭) sowie Verschieben von Musik- und Wetter-Widgets behoben.']
      ]},
      { ver: 'BETA 0.5.0', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['60-FPS-Optimierung für 4K:', 'flüssigere Wiedergabe bei geringerer GPU-/CPU-Last und reparierter 3D-Parallaxe-Effekt.']
      ]},
      { ver: 'BETA 0.4.9', tags: [['FIX', 'tag-fix'], ['STORE', 'tag-engine']], items: [
        ['Themen-Filter & größere Auswahl:', 'Kategorien (Cars, Anime, Cyberpunk usw.) korrigiert, Games/Abstract/Lo-Fi/Pixel Art ergänzt, 2× mehr Treffer und Wallhaven 4K/Ultrawide.']
      ]},
      { ver: 'BETA 0.4.6', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Live & Statisch getrennt:', 'Video- und Foto-Wallpaper separat, echte 4K-MP4-Downloads, genauer Auflösungsfilter und 7 Sortiermodi.']
      ]},
      { ver: 'BETA 0.4.0', tags: [['NEW', 'tag-new'], ['STORE', 'tag-engine']], items: [
        ['Integrierter Store (6 Seiten) & 10 Sprachen:', 'Download mit Qualitätswahl an einem Ort sowie vollständige Übersetzung der App und Widgets.']
      ]},
      { ver: 'BETA 0.2.2', tags: [['NEW', 'tag-new']], items: [
        ['3+ Monitore & Vorschau:', 'Multi-Monitor-Unterstützung bei gemischten Auflösungen sowie Vorschau-Fix nach dem Maximieren.']
      ]},
      { ver: 'BETA 0.1.0', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Musik-Widget & Maus-Effekte:', '⏮ ⏯ ⏭ Steuerung, freies Widget-Dragging, flexible Fenstergröße und Maus-Effekte über Videos/Fotos.']
      ]},
      { ver: 'EARLY ALPHA', tags: [['CORE', 'tag-engine']], items: [
        ['Grundfunktionen:', '28 Szenen, Uhr, Wetter, CPU/RAM-Monitor, Spiel-Autopause, Playlists und Auto-Updates.']
      ]}
    ],
    fr: [
      { ver: 'BETA 0.7.0', latest: true, tags: [['NEW', 'tag-new'], ['UI', 'tag-ui'], ['FIX', 'tag-fix']], items: [
        ['Menu Démarrer complet & touche Win :', 'détecte toutes les apps Windows dont Microsoft Store / UWP et s’ouvre avec la touche Win avec une animation fluide.'],
        ['Audio en direct, appareils & lecteur instantané :', 'curseurs volume/micro fonctionnels, liste défilante des périphériques audio, sélecteur de lecteur et Play/Pause sans latence.'],
        ['Boutons directs & espace de travail :', 'Wi-Fi, Bluetooth, Point d’accès, HDR, Mode sombre et Éclairage nocturne en 1 clic ; les fenêtres maximisées ne chevauchent plus la barre supérieure et le Dock se masque en douceur.']
      ]},
      { ver: 'BETA 0.6.1', tags: [['UI', 'tag-ui'], ['PERF', 'tag-engine']], items: [
        ['Dock verre & Top Bar à 3 îlots:', 'physique fluide 60 FPS, icônes 256×256 nettes, menu Démarrer personnalisé et Bento Control Center avec volume, calendrier et sélecteur de fenêtres.'],
        ['Personnalisation du verre:', 'curseurs d’opacité, rayon des coins, lueur (Glow), couleur d’accentuation et masquage automatique de la barre des tâches Windows 11.']
      ]},
      { ver: 'BETA 0.6.0', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Module Bureau OS (Fences + Fancy Dock + Top Bar + TWM) :', 'conteneurs, portails de dossiers, tri auto, Quick Hide (Ctrl+Alt+H), dock animé, pavage des fenêtres (Ctrl+Alt+T) et export .auradesk.'],
        ['Flou sélectif (Tilt-Shift / Bokeh / Pinceau) & calculatrice Ctrl+K :', 'masque de netteté interactif et convertisseur d’unités dans la palette.']
      ]},
      { ver: 'BETA 0.5.7', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Choix de résolution pour l’upscale IA :', 'prenez en charge 1080p, 2K (1440p), Ultrawide 21:9, 4K, 5K ou 8K.']
      ]},
      { ver: 'BETA 0.5.6', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Upscale IA 4K pour photos (Real-ESRGAN) :', 'bouton « ✨ En 4K (IA) » pour convertir vos fonds 720p/1080p en vrai 4K net (Anime/Art ou Photo).']
      ]},
      { ver: 'BETA 0.5.5', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Upscale GPU plus net et visible :', 'shader de détails amélioré avec repli GPU pour les vidéos locales — la différence de netteté est immédiate.']
      ]},
      { ver: 'BETA 0.5.4', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Upscale GPU (AMD CAS + Ultra Anime) :', 'nouveau réglage pour fonds vidéo et photo qui améliore nettement la netteté 720p/1080p à 60 FPS.']
      ]},
      { ver: 'BETA 0.5.3', tags: [['FIX', 'tag-fix'], ['UI', 'tag-ui']], items: [
        ['Lecteur instantané et animations :', 'délai supprimé sur pause/changement de piste, animation fluide du bouton ▶/⏸, de l’égaliseur et du titre (y compris YouTube).']
      ]},
      { ver: 'BETA 0.5.2', tags: [['PERF', 'tag-engine']], items: [
        ['Boutique instantanée et réglages plus fluides :', 'mise en cache des pages de la boutique, curseurs sans latence et charge réduite en arrière-plan.']
      ]},
      { ver: 'BETA 0.5.1', tags: [['FIX', 'tag-fix']], items: [
        ['Lecteur sur le bureau :', 'boutons ⏮ ⏯ ⏭ et déplacement des widgets musique et météo corrigés.']
      ]},
      { ver: 'BETA 0.5.0', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Optimisation 60 FPS en 4K :', 'lecture plus fluide avec moins de charge GPU/CPU et parallaxe 3D corrigée.']
      ]},
      { ver: 'BETA 0.4.9', tags: [['FIX', 'tag-fix'], ['STORE', 'tag-engine']], items: [
        ['Filtres thématiques et choix doublé :', 'catégories (Cars, Anime, Cyberpunk...) corrigées, ajout de Games/Abstract/Lo-Fi/Pixel Art, 2× plus de fonds et Wallhaven 4K/Ultrawide.']
      ]},
      { ver: 'BETA 0.4.6', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Animés et statiques séparés :', 'sections vidéo/photo distinctes, vrais téléchargements 4K MP4, filtre de résolution précis et 7 modes de tri.']
      ]},
      { ver: 'BETA 0.4.0', tags: [['NEW', 'tag-new'], ['STORE', 'tag-engine']], items: [
        ['Boutique intégrée (6 sites) & 10 langues :', 'téléchargement en un seul endroit avec choix de qualité et traduction complète de l’application.']
      ]},
      { ver: 'BETA 0.2.2', tags: [['NEW', 'tag-new']], items: [
        ['Support 3+ écrans & Aperçu :', 'gestion multi-écrans à résolutions mixtes et correctif du mode Aperçu après maximisation.']
      ]},
      { ver: 'BETA 0.1.0', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Contrôles musique & effets curseur :', 'boutons ⏮ ⏯ ⏭, widgets déplaçables, fenêtre redimensionnable et effets curseur sur vidéos/photos.']
      ]},
      { ver: 'EARLY ALPHA', tags: [['CORE', 'tag-engine']], items: [
        ['Fonctions de base :', '28 scènes, horloge, météo, moniteur CPU/RAM, pause en jeu, playlists et mises à jour auto.']
      ]}
    ],
    es: [
      { ver: 'BETA 0.7.0', latest: true, tags: [['NEW', 'tag-new'], ['UI', 'tag-ui'], ['FIX', 'tag-fix']], items: [
        ['Menú Inicio completo y tecla Win:', 'indexa todas las apps de Windows incluidas Microsoft Store / UWP y se abre con la tecla Win con animación fluida.'],
        ['Audio real, lista desplazable y reproductor instantáneo:', 'controles reales de volumen/micrófono, lista desplazable de dispositivos de audio, selector de reproductor y Play/Pause sin retraso.'],
        ['Interruptores directos y área de trabajo:', 'Wi-Fi, Bluetooth, Zona Wi-Fi, HDR, Modo oscuro y Luz nocturna en 1 clic; las ventanas maximizadas ya no quedan bajo la barra superior y el Dock se oculta suavemente.']
      ]},
      { ver: 'BETA 0.6.1', tags: [['UI', 'tag-ui'], ['PERF', 'tag-engine']], items: [
        ['Dock de cristal y Top Bar de 3 islas:', 'física fluida a 60 FPS, iconos nítidos 256×256, menú Inicio propio y Bento Control Center con volumen, calendario y selector de ventanas.'],
        ['Ajustes flexibles de cristal:', 'controles de opacidad, radio de esquinas, brillo (Glow), color de acento y ocultación automática de la barra de tareas de Windows 11.']
      ]},
      { ver: 'BETA 0.6.0', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Módulo Escritorio OS (Fences + Fancy Dock + Top Bar + TWM):', 'contenedores, portales de carpetas, auto-orden, Quick Hide (Ctrl+Alt+H), dock con ampliación, mosaico de ventanas (Ctrl+Alt+T) y exportación .auradesk.'],
        ['Desenfoque selectivo (Tilt-Shift / Bokeh / Pincel) y calculadora Ctrl+K:', 'editor de máscara con pincel y conversor de unidades integrado.']
      ]},
      { ver: 'BETA 0.5.7', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Selector de resolución para reescalado IA:', 'ahora puedes elegir 1080p, 2K (1440p), Ultrawide 21:9, 4K, 5K u 8K.']
      ]},
      { ver: 'BETA 0.5.6', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Reescalado IA a 4K para fotos (Real-ESRGAN):', 'botón «✨ A 4K (IA)» para convertir imágenes 720p/1080p en 4K real (Anime/Arte o Foto) y guardarlas en tu biblioteca.']
      ]},
      { ver: 'BETA 0.5.5', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Reescalado GPU más potente y visible:', 'shader de detalles mejorado con respaldo GPU para videos locales para notar la nitidez al instante.']
      ]},
      { ver: 'BETA 0.5.4', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Reescalado GPU (AMD CAS + Ultra Anime):', 'nuevo ajuste para fondos de video y foto que mejora realmente la nitidez 720p/1080p a 60 FPS.']
      ]},
      { ver: 'BETA 0.5.3', tags: [['FIX', 'tag-fix'], ['UI', 'tag-ui']], items: [
        ['Reproductor instantáneo y animaciones:', 'eliminado el retraso al pausar o cambiar pista, con animación suave del botón ▶/⏸, ecualizador y título (también en YouTube).']
      ]},
      { ver: 'BETA 0.5.2', tags: [['PERF', 'tag-engine']], items: [
        ['Tienda instantánea y controles más fluidos:', 'caché de páginas de la tienda, deslizadores sin tirones y menor consumo en segundo plano.']
      ]},
      { ver: 'BETA 0.5.1', tags: [['FIX', 'tag-fix']], items: [
        ['Reproductor en el escritorio:', 'corregidos los botones ⏮ ⏯ ⏭ y el arrastre de los widgets de música y clima.']
      ]},
      { ver: 'BETA 0.5.0', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Optimización 60 FPS para 4K:', 'reproducción más fluida con menor uso de GPU/CPU y paralaje 3D corregido.']
      ]},
      { ver: 'BETA 0.4.9', tags: [['FIX', 'tag-fix'], ['STORE', 'tag-engine']], items: [
        ['Filtros de temas y más variedad:', 'categorías (Cars, Anime, Cyberpunk...) corregidas, nuevos temas Games/Abstract/Lo-Fi/Pixel Art, 2× más fondos y Wallhaven 4K/Ultrawide.']
      ]},
      { ver: 'BETA 0.4.6', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Animados y estáticos por separado:', 'secciones de video y foto separadas, descargas 4K MP4 reales, filtro de resolución preciso y 7 modos de orden.']
      ]},
      { ver: 'BETA 0.4.0', tags: [['NEW', 'tag-new'], ['STORE', 'tag-engine']], items: [
        ['Tienda integrada (6 sitios) y 10 idiomas:', 'descargas con selector de calidad en un solo lugar y traducción completa de la app.']
      ]},
      { ver: 'BETA 0.2.2', tags: [['NEW', 'tag-new']], items: [
        ['Soporte para 3+ monitores y Vista previa:', 'soporte multimonitor con distintas resoluciones y corrección de Vista previa al maximizar.']
      ]},
      { ver: 'BETA 0.1.0', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Control de música y efectos de cursor:', 'botones ⏮ ⏯ ⏭, widgets arrastrables, ventana redimensionable y efectos de cursor sobre videos/fotos.']
      ]},
      { ver: 'EARLY ALPHA', tags: [['CORE', 'tag-engine']], items: [
        ['Funciones base:', '28 escenas, reloj, clima, monitor CPU/RAM, pausa en juegos, listas y actualizaciones automáticas.']
      ]}
    ],
    it: [
      { ver: 'BETA 0.7.0', latest: true, tags: [['NEW', 'tag-new'], ['UI', 'tag-ui'], ['FIX', 'tag-fix']], items: [
        ['Menu Start completo e tasto Win:', 'trova tutte le app Windows incluse Microsoft Store / UWP e si apre con il tasto Win con animazione fluida.'],
        ['Audio live, elenco scorrevole e player istantaneo:', 'slider volume/microfono funzionanti, elenco scorrevole dei dispositivi audio, selezione player e Play/Pause senza ritardi.'],
        ['Interruttori diretti e area di lavoro:', 'Wi-Fi, Bluetooth, Hotspot, HDR, Modalità scura e Luce notturna in 1 clic; le finestre massimizzate restano sotto la barra superiore e il Dock si nasconde dolcemente.']
      ]},
      { ver: 'BETA 0.6.1', tags: [['UI', 'tag-ui'], ['PERF', 'tag-engine']], items: [
        ['Dock vetro e Top Bar a 3 isole:', 'fisica fluida a 60 FPS, icone nitide 256×256, menu Start personalizzato e Bento Control Center con volume, calendario e selettore finestre.'],
        ['Personalizzazione del vetro:', 'cursori per opacità, raggio angoli, bagliore (Glow), colore accento e nascondimento automatico della barra delle applicazioni di Windows 11.']
      ]},
      { ver: 'BETA 0.6.0', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Modulo Desktop OS (Fences + Fancy Dock + Top Bar + TWM):', 'contenitori, portali cartelle, auto-ordine, Quick Hide (Ctrl+Alt+H), dock animato, tiling finestre (Ctrl+Alt+T) ed export .auradesk.'],
        ['Sfocatura selettiva (Tilt-Shift / Bokeh / Pennello) e calcolatrice Ctrl+K:', 'maschera interattiva a pennello e convertitore di unità integrato.']
      ]},
      { ver: 'BETA 0.5.7', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Scelta risoluzione per upscale IA:', 'ora puoi scegliere tra 1080p, 2K (1440p), Ultrawide 21:9, 4K, 5K e 8K.']
      ]},
      { ver: 'BETA 0.5.6', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Upscale IA 4K per foto (Real-ESRGAN):', 'pulsante «✨ In 4K (IA)» per trasformare immagini 720p/1080p in vero 4K nitido (Anime/Art o Foto).']
      ]},
      { ver: 'BETA 0.5.5', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Upscale GPU più incisivo e visibile:', 'shader dettagli potenziato con fallback GPU per i video locali: la maggiore nitidezza si nota subito.']
      ]},
      { ver: 'BETA 0.5.4', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['Upscale GPU (AMD CAS + Ultra Anime):', 'nuova opzione per sfondi video e foto che migliora concretamente la nitidezza 720p/1080p a 60 FPS.']
      ]},
      { ver: 'BETA 0.5.3', tags: [['FIX', 'tag-fix'], ['UI', 'tag-ui']], items: [
        ['Player istantaneo e animazioni:', 'rimosso il ritardo su pausa/cambio brano, aggiunta animazione fluida del pulsante ▶/⏸, equalizzatore e titolo (anche su YouTube).']
      ]},
      { ver: 'BETA 0.5.2', tags: [['PERF', 'tag-engine']], items: [
        ['Store istantaneo e controlli più fluidi:', 'cache delle pagine dello store, slider senza rallentamenti e minore carico in background.']
      ]},
      { ver: 'BETA 0.5.1', tags: [['FIX', 'tag-fix']], items: [
        ['Player sul desktop:', 'risolti i pulsanti ⏮ ⏯ ⏭ e il trascinamento dei widget musica e meteo.']
      ]},
      { ver: 'BETA 0.5.0', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['Ottimizzazione 60 FPS per 4K:', 'riproduzione più fluida con minore carico GPU/CPU e parallasse 3D corretto.']
      ]},
      { ver: 'BETA 0.4.9', tags: [['FIX', 'tag-fix'], ['STORE', 'tag-engine']], items: [
        ['Filtri tematici e più scelta:', 'categorie (Cars, Anime, Cyberpunk...) risolte, aggiunti Games/Abstract/Lo-Fi/Pixel Art, 2× sfondi e Wallhaven 4K/Ultrawide.']
      ]},
      { ver: 'BETA 0.4.6', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Animati e statici separati:', 'sezioni video/foto distinte, veri download 4K MP4, filtro risoluzione preciso e 7 modalità di ordinamento.']
      ]},
      { ver: 'BETA 0.4.0', tags: [['NEW', 'tag-new'], ['STORE', 'tag-engine']], items: [
        ['Store integrato (6 siti) e 10 lingue:', 'download con scelta qualità in un unico posto e traduzione completa dell’app.']
      ]},
      { ver: 'BETA 0.2.2', tags: [['NEW', 'tag-new']], items: [
        ['Supporto 3+ monitor e Anteprima:', 'gestione multi-monitor con risoluzioni miste e fix di Anteprima dopo la massimizzazione.']
      ]},
      { ver: 'BETA 0.1.0', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['Controlli musica ed effetti cursore:', 'pulsanti ⏮ ⏯ ⏭, widget trascinabili, finestra ridimensionabile ed effetti cursore su video/foto.']
      ]},
      { ver: 'EARLY ALPHA', tags: [['CORE', 'tag-engine']], items: [
        ['Funzioni base:', '28 scene, orologio, meteo, monitor CPU/RAM, pausa nei giochi, playlist e aggiornamenti automatici.']
      ]}
    ],
    ja: [
      { ver: 'BETA 0.7.0', latest: true, tags: [['NEW', 'tag-new'], ['UI', 'tag-ui'], ['FIX', 'tag-fix']], items: [
        ['完全なスタートメニュー＆Winキー起動:', 'Microsoft Store / UWPを含む全Windowsアプリを検索でき、Winキーで滑らかなアニメーション付きで開きます。'],
        ['リアルタイム音量・デバイススクロール・即応メディア:', '音量とマイクのリアルタイム調整、オーディオ機器のスクロール切替、プレーヤー選択、遅延ゼロの再生/一時停止に対応。'],
        ['ダイレクト切替＆作業領域の確保:', 'Wi-Fi・Bluetooth・ホットスポット・HDR・ダークモード・夜間モードを1クリックで切替。最大化ウィンドウが上部バーに重ならず、ドックも滑らかに自動非表示になります。']
      ]},
      { ver: 'BETA 0.6.1', tags: [['UI', 'tag-ui'], ['PERF', 'tag-engine']], items: [
        ['透過ガラスDock ＆ 3アイランドTop Bar:', '滑らかな60FPS物理アニメーション、高解像度256×256アイコン、専用スタートメニュー、音量・カレンダー・ウィンドウ切替対応のBento Control Centerを搭載。'],
        ['柔軟なガラス設定と最適化:', '透明度・角丸・発光強度(Glow)・アクセントカラー調整とWindows 11タスクバーの自動非表示に対応。']
      ]},
      { ver: 'BETA 0.6.0', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['デスクトップ OS（Fences・Fancy Dock・Top Bar・TWM）:', 'コンテナ＆フォルダポータル、自動整理、Quick Hide (Ctrl+Alt+H)、拡大ドック、ウィンドウ整列 (Ctrl+Alt+T)、.auradesk書出に対応。'],
        ['選択的ぼかし（チルトシフト・ボケ・ブラシ）＆ Ctrl+K電卓:', 'ブラシマスク描画とコマンドパレットの計算・単位変換機能を追加。']
      ]},
      { ver: 'BETA 0.5.7', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['AI高画質化の解像度選択:', '1080p・2K (1440p)・Ultrawide 21:9・4K・5K・8Kから出力サイズを選べるようになりました。']
      ]},
      { ver: 'BETA 0.5.6', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['AI 4K高画質化 (Real-ESRGAN):', '静止画壁紙に「✨ 4K化 (AI)」ボタンを追加。アニメ・写真モードで本物の4K画像を生成してライブラリに保存します。']
      ]},
      { ver: 'BETA 0.5.5', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['GPUアップスケール強化:', '細部再現シェーダーとローカル動画向けGPUフォールバックを強化し、オンにした瞬間の鮮明さの差がはっきり分かるようにしました。']
      ]},
      { ver: 'BETA 0.5.4', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['GPUアップスケール（AMD CAS / ウルトラアニメ）:', '動画・静止画の720p/1080p壁紙をGPUでリアルタイムに鮮明化する新設定を追加しました。']
      ]},
      { ver: 'BETA 0.5.3', tags: [['FIX', 'tag-fix'], ['UI', 'tag-ui']], items: [
        ['プレーヤー即時応答＆アニメーション:', '一時停止・曲送りの遅延を解消し、▶/⏸ボタン・イコライザー・曲名切替の滑らかなアニメーションを追加（YouTube対応）。']
      ]},
      { ver: 'BETA 0.5.2', tags: [['PERF', 'tag-engine']], items: [
        ['ストア高速化＆設定の滑らかさ向上:', 'ストアページのキャッシュで瞬時に表示、スライダー操作の遅延解消とバックグラウンド負荷の軽減。']
      ]},
      { ver: 'BETA 0.5.1', tags: [['FIX', 'tag-fix']], items: [
        ['デスクトップ再生操作:', '⏮ ⏯ ⏭ ボタンおよび音楽・天気ウィジェットのドラッグ移動を修正しました。']
      ]},
      { ver: 'BETA 0.5.0', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['4K動画の60 FPS最適化:', 'GPU/CPU負荷を軽減して再生を滑らかにし、3Dパララックスを修正しました。']
      ]},
      { ver: 'BETA 0.4.9', tags: [['FIX', 'tag-fix'], ['STORE', 'tag-engine']], items: [
        ['テーマフィルターと壁紙数拡大:', 'Cars・Anime・Cyberpunk等を修正しGames/Abstract/Lo-Fi/Pixel Art追加、表示数2倍＆Wallhaven 4K/Ultrawide対応。']
      ]},
      { ver: 'BETA 0.4.6', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['ライブと静止画を分離:', '動画・静止画の別表示、本物の4K MP4保存、正確な解像度フィルターと7種類の並び替え。']
      ]},
      { ver: 'BETA 0.4.0', tags: [['NEW', 'tag-new'], ['STORE', 'tag-engine']], items: [
        ['アプリ内ストア（6サイト）＆10言語対応:', '画質選択付きワンクリック導入とアプリ全体の完全翻訳。']
      ]},
      { ver: 'BETA 0.2.2', tags: [['NEW', 'tag-new']], items: [
        ['3台以上のマルチモニター＆プレビュー:', '混在解像度モニター対応と最大化後のプレビュー修正。']
      ]},
      { ver: 'BETA 0.1.0', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['音楽コントロール＆カーソル効果:', '⏮ ⏯ ⏭操作、ウィジェット自由移動、ウィンドウ操作改善、動画・画像上のカーソル効果対応。']
      ]},
      { ver: 'EARLY ALPHA', tags: [['CORE', 'tag-engine']], items: [
        ['基本機能:', '28シーン、時計、天気、CPU/RAMモニター、ゲーム中自動停止、プレイリスト、自動更新。']
      ]}
    ],
    ko: [
      { ver: 'BETA 0.7.0', latest: true, tags: [['NEW', 'tag-new'], ['UI', 'tag-ui'], ['FIX', 'tag-fix']], items: [
        ['전체 시작 메뉴 및 Win 키 실행:', 'Microsoft Store / UWP를 포함한 모든 Windows 앱을 검색하며, Win 키로 부드러운 애니메이션과 함께 열립니다.'],
        ['실시간 오디오, 장치 스크롤 및 즉시 미디어 제어:', '볼륨/마이크 실시간 조절, 스크롤 가능한 오디오 입출력 장치 목록, 플레이어 선택 및 지연 없는 재생/일시정지.'],
        ['직접 토글 및 작업 영역 확보:', 'Wi-Fi, Bluetooth, 핫스팟, HDR, 다크 모드, 야간 모드를 원클릭 전환하며 최대화 창이 상단 바와 겹치지 않고 독이 부드럽게 자동 숨김됩니다.']
      ]},
      { ver: 'BETA 0.6.1', tags: [['UI', 'tag-ui'], ['PERF', 'tag-engine']], items: [
        ['투명 글래스 Dock 및 3아일랜드 Top Bar:', '부드러운 60FPS 물리 애니메이션, 선명한 256×256 아이콘, 자체 시작 메뉴, 볼륨·달력·창 전환 기능이 있는 Bento Control Center를 추가했습니다.'],
        ['유연한 글래스 설정 및 최적화:', '투명도, 모서리 둥글기, 발광 강도(Glow), 강조 색상 조절 및 Windows 11 작업 표시줄 자동 숨기기를 지원합니다.']
      ]},
      { ver: 'BETA 0.6.0', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['데스크톱 OS 모듈 (Fences + Fancy Dock + Top Bar + TWM):', '스마트 컨테이너, 폴더 포털, 자동 정리, 빠른 숨기기(Ctrl+Alt+H), 확대 독, 창 타일링(Ctrl+Alt+T), .auradesk 내보내기 지원.'],
        ['선택적 블러 (틸트 시프트 / 보케 / 브러시) 및 Ctrl+K 계산기:', '브러시 포커스 마스크 편집기와 명령 팔레트 단위 변환기를 추가했습니다.']
      ]},
      { ver: 'BETA 0.5.7', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['AI 업스케일 해상도 선택:', '1080p, 2K (1440p), 울트라와이드 21:9, 4K, 5K, 8K 중 원하는 해상도로 변환할 수 있습니다.']
      ]},
      { ver: 'BETA 0.5.6', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['AI 4K 사진 업스케일 (Real-ESRGAN):', '사진 배경화면에 「✨ 4K 변환 (AI)」 버튼을 추가해 애니/사진 모드로 선명한 4K 파일을 생성합니다.']
      ]},
      { ver: 'BETA 0.5.5', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['더 선명해진 GPU 업스케일:', '디테일 셰이더와 로컬 비디오용 GPU 폴백을 강화해 켰을 때 화질 차이가 즉시 눈에 띄도록 개선했습니다.']
      ]},
      { ver: 'BETA 0.5.4', tags: [['NEW', 'tag-new'], ['UI', 'tag-ui']], items: [
        ['GPU 업스케일 (AMD CAS / 울트라 애니):', '비디오·사진 배경화면의 720p/1080p 화질을 60 FPS GPU 셰이더로 선명하게 개선하는 새 옵션을 추가했습니다.']
      ]},
      { ver: 'BETA 0.5.3', tags: [['FIX', 'tag-fix'], ['UI', 'tag-ui']], items: [
        ['플레이어 즉시 반응 및 애니메이션:', '일시정지·곡 전환 지연을 없애고 ▶/⏸ 버튼, 이퀄라이저, 곡 제목 전환 애니메이션을 추가했습니다(YouTube 포함).']
      ]},
      { ver: 'BETA 0.5.2', tags: [['PERF', 'tag-engine']], items: [
        ['즉시 열리는 스토어 및 부드러운 설정:', '스토어 페이지 캐싱으로 즉시 전환, 슬라이더 지연 제거 및 백그라운드 부하 감소.']
      ]},
      { ver: 'BETA 0.5.1', tags: [['FIX', 'tag-fix']], items: [
        ['바탕화면 플레이어 제어:', '⏮ ⏯ ⏭ 트랙 전환 및 음악·날씨 위젯 드래그 이동을 수정했습니다.']
      ]},
      { ver: 'BETA 0.5.0', tags: [['PERF', 'tag-engine'], ['FIX', 'tag-fix']], items: [
        ['4K 60 FPS 최적화:', 'GPU/CPU 사용량을 줄여 더 부드럽게 재생되며 3D 패럴랙스를 수정했습니다.']
      ]},
      { ver: 'BETA 0.4.9', tags: [['FIX', 'tag-fix'], ['STORE', 'tag-engine']], items: [
        ['주제 필터 및 더 많은 배경화면:', 'Cars·Anime·Cyberpunk 등 수정, Games/Abstract/Lo-Fi/Pixel Art 추가, 페이지당 2배 확대 및 Wallhaven 4K/Ultrawide 지원.']
      ]},
      { ver: 'BETA 0.4.6', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['라이브·일반 분리 및 4K MP4:', '비디오/사진 분리 보기, 진짜 4K 영상 저장, 정확한 해상도 필터 및 7가지 정렬 모드.']
      ]},
      { ver: 'BETA 0.4.0', tags: [['NEW', 'tag-new'], ['STORE', 'tag-engine']], items: [
        ['내장 스토어(6개 사이트) 및 10개 언어:', '화질 선택 원클릭 다운로드와 앱·위젯 전체 번역.']
      ]},
      { ver: 'BETA 0.2.2', tags: [['NEW', 'tag-new']], items: [
        ['3대 이상 멀티 모니터 및 미리보기:', '혼합 해상도 지원과 창 최대화 후 미리보기 수정.']
      ]},
      { ver: 'BETA 0.1.0', tags: [['NEW', 'tag-new'], ['FIX', 'tag-fix']], items: [
        ['음악 제어 및 커서 효과:', '⏮ ⏯ ⏭ 버튼, 위젯 자유 이동, 창 크기 조절 개선, 비디오/사진 위 커서 효과 지원.']
      ]},
      { ver: 'EARLY ALPHA', tags: [['CORE', 'tag-engine']], items: [
        ['기본 기능:', '28개 씬, 시계, 날씨, CPU/RAM 모니터, 게임 자동 일시정지, 재생목록 및 자동 업데이트.']
      ]}
    ]
  };
  function renderUpdatesTimeline(code) {
    var box = document.getElementById('updatesTimeline');
    if (!box) return;
    var list = CHANGELOG_I18N[code] || CHANGELOG_I18N.en;
    box.innerHTML = list.map(function (rel) {
      var tagsHtml = (rel.tags || []).map(function (t) {
        return '<span class="upd-tag ' + t[1] + '">' + escapeHtml(t[0]) + '</span>';
      }).join('');
      var itemsHtml = (rel.items || []).map(function (it) {
        return '<li><b>' + escapeHtml(it[0]) + '</b> ' + escapeHtml(it[1]) + '</li>';
      }).join('');
      return '<div class="upd-release-card' + (rel.latest ? ' is-latest' : '') + '">' +
        '<div class="upd-rel-head"><span class="upd-rel-ver">' + escapeHtml(rel.ver) + '</span>' + tagsHtml + '</div>' +
        '<ul class="upd-rel-list">' + itemsHtml + '</ul></div>';
    }).join('');
  }

  var lastAppliedLang = null;

  function debounce(fn, waitMs) {
    var timer = null;
    return function () {
      var ctx = this, args = arguments;
      if (timer) clearTimeout(timer);
      timer = setTimeout(function () {
        timer = null;
        fn.apply(ctx, args);
      }, waitMs);
    };
  }

  function rafThrottle(fn) {
    var rafId = 0, lastArgs = null, lastCtx = null;
    return function () {
      lastCtx = this;
      lastArgs = arguments;
      if (rafId) return;
      rafId = requestAnimationFrame(function () {
        rafId = 0;
        var a = lastArgs, c = lastCtx;
        lastArgs = null; lastCtx = null;
        fn.apply(c, a);
      });
    };
  }

  function createBridgeThrottler(fn, minIntervalMs) {
    var lastSent = 0, pending = false, timer = null, lastArgs = null;
    var interval = minIntervalMs || 32;
    function flush() {
      if (timer) { clearTimeout(timer); timer = null; }
      if (!pending) return;
      pending = false;
      lastSent = performance.now ? performance.now() : Date.now();
      var a = lastArgs;
      lastArgs = null;
      fn.apply(null, a);
    }
    function invoke() {
      lastArgs = arguments;
      pending = true;
      var now = performance.now ? performance.now() : Date.now();
      var remaining = interval - (now - lastSent);
      if (remaining <= 0) {
        flush();
      } else if (!timer) {
        timer = setTimeout(flush, remaining);
      }
    }
    invoke.flush = flush;
    return invoke;
  }

  var SVG_PLAY = '<svg viewBox="0 0 24 24" fill="currentColor" stroke="none"><polygon points="6 4 20 12 6 20 6 4"/></svg>';
  var SVG_PAUSE = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="6" y="4" width="4" height="16" rx="1"/><rect x="14" y="4" width="4" height="16" rx="1"/></svg>';
  var SVG_VOL = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><path d="M15.54 8.46a5 5 0 0 1 0 7.07"/><path d="M19.07 4.93a10 10 0 0 1 0 14.14"/></svg>';
  var SVG_MUTE = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><line x1="23" y1="9" x2="17" y2="15"/><line x1="17" y1="9" x2="23" y2="15"/></svg>';

  function applyPauseUiState(paused) {
    var btnPause = document.getElementById('btnPause');
    if (btnPause) {
      btnPause.classList.toggle('active', !!paused);
      btnPause.innerHTML = paused ? SVG_PLAY : SVG_PAUSE;
    }
    var dict = getLangDict();
    var statusPill = document.getElementById('statusPill');
    if (statusPill) statusPill.classList.toggle('paused', !!paused);
    var stEl = document.getElementById('statusText');
    if (stEl) stEl.textContent = paused ? dict.statusPaused : dict.statusActive;
  }

  function applyMuteUiState(muted) {
    var btnMute = document.getElementById('btnMute');
    if (btnMute) {
      btnMute.classList.toggle('active', !!muted);
      btnMute.innerHTML = muted ? SVG_MUTE : SVG_VOL;
    }
  }

  function applyWallpaperOptimistic(wpId, monIdx) {
    if (!appState || !appState.Settings || !wpId) return;
    if (!appState.Settings.MonitorWallpapers) appState.Settings.MonitorWallpapers = {};
    if (monIdx >= 0) {
      appState.Settings.MonitorWallpapers[String(monIdx)] = wpId;
    } else if (monitors.length > 0) {
      monitors.forEach(function (m) { appState.Settings.MonitorWallpapers[String(m.index)] = wpId; });
    } else {
      appState.Settings.MonitorWallpapers['0'] = wpId;
    }
    patchGridStateInPlace();
  }

  function applyLanguage(code, force) {
    var lang = I18N[code] ? code : 'ru';
    var dict = I18N[lang];
    if (appState && appState.Settings) {
      var stEl = document.getElementById('statusText');
      if (stEl) stEl.textContent = appState.Settings.GlobalPause ? dict.statusPaused : dict.statusActive;
    }
    if (!force && lastAppliedLang === lang) return;
    lastAppliedLang = lang;
    document.documentElement.lang = lang;
    document.querySelectorAll('[data-i18n]').forEach(function (el) {
      var k = el.getAttribute('data-i18n');
      if (dict[k]) el.textContent = dict[k];
    });
    document.querySelectorAll('[data-i18n-ph]').forEach(function (el) {
      var k = el.getAttribute('data-i18n-ph');
      if (dict[k]) el.placeholder = dict[k];
    });
    var searchEl = document.getElementById('searchInput');
    if (searchEl && dict.searchPh) searchEl.placeholder = dict.searchPh;
    var monAllOpt = document.querySelector('#monitorSelect option[value="-1"]');
    if (monAllOpt && dict.allMonitors) monAllOpt.textContent = dict.allMonitors;
    renderUpdatesTimeline(lang);
  }

  // === 3-PHASE GPU LAUNCH CHOREOGRAPHY ===
  var bootStartTime = (window.performance && performance.now) ? performance.now() : Date.now();
  var bootWaitingTimer = null;
  var bootSafetyTimer = null;

  function setBootProgress(ratio, statusText) {
    var fill = document.getElementById('bootBarFill');
    var log = document.getElementById('bootLog');
    if (fill) fill.style.transform = 'scaleX(' + Math.max(0.05, Math.min(1, ratio)) + ')';
    if (log && statusText) log.textContent = statusText;
  }

  // Phase 1 -> Phase 2 initial GPU sweep
  requestAnimationFrame(function () {
    setBootProgress(0.32, 'ЗАГРУЗКА БИБЛИОТЕКИ И ШЕЙДЕРОВ...');
    setTimeout(function () {
      if (!bootDismissed) setBootProgress(0.72, 'СИНХРОНИЗАЦИЯ WASAPI И МОНТАЖ СЦЕН...');
    }, 340);
  });

  // Fallback (>1.5s): switch to gentle cyclic ambient pulse until data arrives
  bootWaitingTimer = setTimeout(function () {
    if (bootDismissed) return;
    var splash = document.getElementById('bootSplash');
    if (splash) splash.classList.add('waiting');
    setBootProgress(0.84, 'ПОДГОТОВКА ЖИВЫХ ОБОЕВ...');
  }, 1500);

  function dismissBootSplash() {
    if (bootDismissed) return;
    bootDismissed = true;
    if (bootWaitingTimer) { clearTimeout(bootWaitingTimer); bootWaitingTimer = null; }
    if (bootSafetyTimer) { clearTimeout(bootSafetyTimer); bootSafetyTimer = null; }

    var now = (window.performance && performance.now) ? performance.now() : Date.now();
    var elapsed = now - bootStartTime;
    // Keep total Phase 1+2+3 choreography ~1.25–1.45s so reveal feels intentional and smooth
    var remainingPhase2 = Math.max(120, 880 - elapsed);

    setBootProgress(1.0, 'ENGINE ONLINE · 60 FPS · READY');

    setTimeout(function () {
      var splash = document.getElementById('bootSplash');
      var shell = document.getElementById('appShell');
      if (splash) {
        splash.classList.remove('waiting');
        splash.classList.add('done');
      }
      if (shell) shell.classList.remove('launching');

      // Remove splash completely from DOM after Phase 3 completes so it uses 0 memory
      setTimeout(function () {
        if (splash && splash.parentNode) splash.parentNode.removeChild(splash);
        if (shell) shell.classList.add('boot-complete');
        // Load heavy WebGL ambient backdrop ONLY AFTER reveal completes -> locked 60 FPS startup!
        ambientAllowed = true;
        if (pendingAmbientWp) updateAmbientBackdrop(pendingAmbientWp);
      }, 640);
    }, remainingPhase2);
  }
  // Safety net only if host bridge never answers (8s)
  bootSafetyTimer = setTimeout(dismissBootSplash, 8000);

  var starterSceneTemplate = `<!DOCTYPE html>
<html>
<head>
<meta charset="utf-8">
<style>
  html, body, canvas { margin:0; padding:0; width:100%; height:100%; overflow:hidden; background:#050811; display:block; }
</style>
<script>
  window.__aura = { audio:{bands:[],bass:0}, mouse:{x:0.5,y:0.5}, paused:false };
  window.__auraAudioData = function(a){ window.__aura.audio = a; };
  window.__auraMouse = function(mX,mY){ window.__aura.mouse = {x:mX,y:mY}; };
  window.__auraState = function(s){ if(s) window.__aura.paused = !!s.paused; };
</script>
</head>
<body>
<canvas id="c"></canvas>
<script>
  var c = document.getElementById('c'), ctx = c.getContext('2d');
  function resize(){ c.width = innerWidth; c.height = innerHeight; }
  addEventListener('resize', resize); resize();

  var t = 0;
  function draw() {
    requestAnimationFrame(draw);
    if (window.__aura.paused || document.hidden) return;
    t += 0.02;
    var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
    ctx.fillStyle = 'rgba(5, 8, 17, 0.22)';
    ctx.fillRect(0, 0, c.width, c.height);

    var cx = window.__aura.mouse.x * c.width;
    var cy = window.__aura.mouse.y * c.height;
    var r = 64 + Math.sin(t) * 20 + bass * 140;

    var g = ctx.createRadialGradient(cx, cy, 4, cx, cy, r);
    g.addColorStop(0, '#00f0ff');
    g.addColorStop(0.5, '#8b5cf688');
    g.addColorStop(1, 'transparent');
    ctx.fillStyle = g;
    ctx.beginPath();
    ctx.arc(cx, cy, r, 0, Math.PI * 2);
    ctx.fill();
  }
  draw();
</script>
</body>
</html>`;

  function send(action, payload) {
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage(JSON.stringify(Object.assign({ action: action }, payload || {})));
    }
  }

  function showToast(msg) {
    var el = document.getElementById('toast');
    el.textContent = msg;
    el.classList.add('show');
    if (toastTimer) clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { el.classList.remove('show'); }, 2200);
  }

  // === HOLD-TO-PEEK (UI FADE-OUT) ===
  function setPeeking(active) {
    document.body.classList.toggle('peeking', !!active);
    syncAmbientState(60);
  }

  var btnPeek = document.getElementById('btnPeek');
  var peekByMouse = false;
  btnPeek.addEventListener('mousedown', function (e) {
    if (e.button !== 0) return;
    peekByMouse = true;
    setPeeking(true);
  });
  window.addEventListener('mouseup', function () {
    if (peekByMouse) {
      peekByMouse = false;
      setPeeking(false);
    }
  });
  window.addEventListener('blur', function () { peekByMouse = false; setPeeking(false); });

  window.addEventListener('keydown', function (e) {
    var tag = (document.activeElement && document.activeElement.tagName || '').toLowerCase();
    var inInput = (tag === 'input' || tag === 'textarea' || tag === 'select');

    if (e.ctrlKey && e.key.toLowerCase() === 'k') {
      e.preventDefault();
      openCommandPalette();
      return;
    }
    if (e.ctrlKey && e.key >= '1' && e.key <= '7') {
      e.preventDefault();
      var tabIdx = parseInt(e.key, 10) - 1;
      if (navButtons[tabIdx]) navButtons[tabIdx].click();
      return;
    }
    if (e.ctrlKey && e.key.toLowerCase() === 'f') {
      e.preventDefault();
      var s = document.getElementById('searchInput');
      if (s) { s.focus(); s.select(); }
      return;
    }
    if (e.ctrlKey && e.key.toLowerCase() === 'i') {
      e.preventDefault();
      send('importFiles');
      return;
    }
    if (inInput) return;

    if (e.code === 'Space' && !e.repeat) {
      e.preventDefault();
      setPeeking(true);
    } else if (e.key === 'Enter' && selectedWpId) {
      var monIdx = parseInt(document.getElementById('monitorSelect').value, 10);
      var resolvedMon = isNaN(monIdx) ? -1 : monIdx;
      applyWallpaperOptimistic(selectedWpId, resolvedMon);
      send('applyWallpaper', { wallpaperId: selectedWpId, monitorIndex: resolvedMon });
      showToast(getLangDict().toastApplied);
    } else if ((e.key === 'ArrowRight' || e.key === 'ArrowLeft') && appState && appState.Library && appState.Library.length > 0) {
      var idx = appState.Library.findIndex(function (x) { return x.Id === selectedWpId; });
      if (idx === -1) idx = 0;
      else idx = (idx + (e.key === 'ArrowRight' ? 1 : -1) + appState.Library.length) % appState.Library.length;
      selectedWpId = appState.Library[idx].Id;
      patchGridStateInPlace();
      renderInspector(true);
    }
  });
  window.addEventListener('keyup', function (e) {
    if (e.code === 'Space') setPeeking(false);
  });

  function syncAmbientState(targetFps) {
    var frame = document.getElementById('ambientPreview');
    try {
      if (frame && frame.contentWindow && frame.contentWindow.__auraState) {
        frame.contentWindow.__auraState({
          paused: uiHidden || (appState && appState.Settings && appState.Settings.GlobalPause),
          muted: true,
          fpsLimit: targetFps || 30
        });
      }
    } catch (e) {}
  }

  function updateAmbientBackdrop(wp) {
    if (!wp) return;
    if (!ambientAllowed) {
      pendingAmbientWp = wp;
      return;
    }
    var frame = document.getElementById('ambientPreview');
    var vid = document.getElementById('ambientVideo');
    var img = document.getElementById('ambientImg');
    var url = previewUrls[wp.Id] || '';
    if (!url || url === currentAmbientUrl) return;
    currentAmbientUrl = url;

    // Reset all ambient layers cleanly
    try {
      if (frame && frame.contentWindow && frame.contentWindow.__auraDispose) frame.contentWindow.__auraDispose();
    } catch (e) {}
    if (vid) { vid.pause(); vid.removeAttribute('src'); vid.load(); vid.style.display = 'none'; }
    if (img) { img.removeAttribute('src'); img.style.display = 'none'; }
    if (frame) { frame.style.display = 'none'; }

    if (wp.Type === 'video' && vid) {
      vid.src = url;
      vid.style.display = 'block';
      vid.play().catch(function () {});
      if (frame && frame.src !== 'about:blank') frame.src = 'about:blank';
    } else if (wp.Type === 'image' && img) {
      img.src = url;
      img.style.display = 'block';
      if (frame && frame.src !== 'about:blank') frame.src = 'about:blank';
    } else if (frame) {
      frame.style.display = 'block';
      frame.src = url;
      frame.onload = function () {
        try {
          if (frame.contentWindow && frame.contentWindow.__auraUpdateParams && wp.Params) {
            frame.contentWindow.__auraUpdateParams(wp.Params);
          }
          syncAmbientState(60);
        } catch (e) {}
      };
    }
  }

  // Drag & Drop visual overlay
  var dragDepth = 0;
  window.addEventListener('dragenter', function (e) { e.preventDefault(); dragDepth++; document.getElementById('dropOverlay').classList.add('visible'); });
  window.addEventListener('dragleave', function (e) { e.preventDefault(); dragDepth--; if (dragDepth <= 0) { dragDepth = 0; document.getElementById('dropOverlay').classList.remove('visible'); } });
  window.addEventListener('dragover', function (e) { e.preventDefault(); });
  window.addEventListener('drop', function (e) { e.preventDefault(); dragDepth = 0; document.getElementById('dropOverlay').classList.remove('visible'); });

  // Quick Performance Mode switcher (Eco 15 -> Balanced 30 -> Ultra 60) with Optimistic UI
  document.getElementById('btnFpsCycle').addEventListener('click', function () {
    if (!appState) return;
    var cur = appState.Settings.FpsLimit;
    var next = cur === 60 ? 30 : (cur === 30 ? 15 : 60);
    var label = next === 60 ? 'ULTRA (60 FPS)' : (next === 30 ? 'BALANCED (30 FPS)' : 'ECO (15 FPS)');
    var hudLabel = next === 15 ? 'ECO · 15 FPS' : (next === 30 ? 'BAL · 30 FPS' : 'ULTRA · 60 FPS');
    appState.Settings.FpsLimit = next;
    var hudFpsEl = document.getElementById('hudFps');
    if (hudFpsEl) hudFpsEl.textContent = hudLabel;
    patchGridStateInPlace();
    send('setFpsQuick', { fps: next });
    showToast('Режим производительности: ' + label);
  });

  // Unified Native Wallpaper Store (Live Video vs Static Photo + All 6 Sites)
  var wsType = 'live';
  var wsSource = 'all';
  var wsQuery = '';
  var wsPage = 1;
  var wsQuality = 'all';
  var wsLoadedOnce = false;
  var wsItemsCache = [];
  var wsInstalledSet = {};

  function syncWsSourcePills() {
    var activeVisible = false;
    document.querySelectorAll('#wsSourcePills .filter-pill').forEach(function (p) {
      var kind = p.getAttribute('data-kind') || 'all';
      var show = (wsType === 'all') || (kind === 'all') || (kind === wsType);
      p.style.display = show ? '' : 'none';
      if (show && p.classList.contains('active')) activeVisible = true;
    });
    if (!activeVisible) {
      wsSource = 'all';
      document.querySelectorAll('#wsSourcePills .filter-pill').forEach(function (p) {
        p.classList.toggle('active', p.getAttribute('data-src') === 'all');
      });
    }
  }
  syncWsSourcePills();

  function triggerWorkshopSearch(scrollTop) {
    wsLoadedOnce = true;
    var grid = document.getElementById('workshopGrid');
    var pageLbl = document.getElementById('wsPageLabel');
    var pageLblBot = document.getElementById('wsPageLabelBot');
    if (pageLbl) pageLbl.textContent = String(wsPage);
    if (pageLblBot) pageLblBot.textContent = String(wsPage);
    if (scrollTop) {
      var catTab = document.getElementById('tab-catalog');
      if (catTab) catTab.scrollTo({ top: 0, behavior: 'smooth' });
    }
    if (grid) {
      grid.innerHTML = '<div class="skeleton-card"></div><div class="skeleton-card"></div><div class="skeleton-card"></div><div class="skeleton-card"></div><div class="skeleton-card"></div><div class="skeleton-card"></div>';
    }
    var effectiveSource = (wsSource === 'all') ? wsType : wsSource;
    send('workshopSearch', { query: wsQuery, source: effectiveSource, page: wsPage, quality: wsQuality });
  }

  function renderWorkshopGrid(items) {
    wsItemsCache = items || [];
    var grid = document.getElementById('workshopGrid');
    if (!grid) return;
    var dict = getLangDict();
    if (!wsItemsCache.length) {
      grid.innerHTML = '<div style="grid-column:1/-1;padding:32px;text-align:center;color:var(--text-secondary);">' + escapeHtml(dict.wsEmpty || 'No results') + '</div>';
      return;
    }
    grid.innerHTML = '';
    var wsFrag = document.createDocumentFragment();
    wsItemsCache.forEach(function (it) {
      var card = document.createElement('div');
      card.className = 'ws-card';
      var mediaHtml = '';
      if (it.ThumbUrl) {
        mediaHtml = '<img src="' + escapeHtml(it.ThumbUrl) + '" loading="lazy" alt="" />';
      } else if (it.PreviewUrl) {
        mediaHtml = '<video src="' + escapeHtml(it.PreviewUrl) + '#t=0.4" muted playsinline loop preload="metadata"></video>';
      }
      var isDone = !!wsInstalledSet[it.Id];
      var quals = (it.Qualities && it.Qualities.length > 1) ? it.Qualities : null;
      var qualHtml = '';
      if (quals) {
        qualHtml = '<select class="ws-qual-sel">' + quals.map(function (q, qi) {
          return '<option value="' + qi + '"' + (qi === 0 ? ' selected' : '') + '>' + escapeHtml(q.Label) + '</option>';
        }).join('') + '</select>';
      }
      card.innerHTML =
        '<div class="ws-thumb-wrap">' +
          mediaHtml +
          '<span class="ws-src-badge">' + escapeHtml(it.Source || 'WEB') + '</span>' +
          '<span class="ws-res-badge">' + escapeHtml(it.Resolution || (it.MediaType === 'video' ? 'MP4' : '4K')) + '</span>' +
        '</div>' +
        '<div class="ws-body">' +
          '<div class="ws-title" title="' + escapeHtml(it.Title) + '">' + escapeHtml(it.Title) + '</div>' +
          '<div class="ws-dl-row">' +
            qualHtml +
            '<button class="btn btn-primary ws-dl-btn' + (isDone ? ' installed' : '') + '" data-ws-id="' + escapeHtml(it.Id) + '">' +
              escapeHtml(isDone ? ('✓ ' + dict.wsInstalled) : dict.wsDownloadBtn) +
            '</button>' +
          '</div>' +
        '</div>';

      // Hover live video preview on MP4 cards
      var thumbWrap = card.querySelector('.ws-thumb-wrap');
      if (it.PreviewUrl && thumbWrap) {
        var existingVid = thumbWrap.querySelector('video');
        if (existingVid) {
          card.addEventListener('mouseenter', function () { existingVid.play().catch(function () {}); });
          card.addEventListener('mouseleave', function () { existingVid.pause(); });
        } else {
          var hoverVid = null;
          card.addEventListener('mouseenter', function () {
            if (!hoverVid) {
              hoverVid = document.createElement('video');
              hoverVid.src = it.PreviewUrl;
              hoverVid.muted = true; hoverVid.loop = true; hoverVid.playsInline = true;
              hoverVid.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;object-fit:cover;';
              thumbWrap.appendChild(hoverVid);
            }
            hoverVid.style.display = 'block';
            hoverVid.play().catch(function () {});
          });
          card.addEventListener('mouseleave', function () {
            if (hoverVid) { hoverVid.pause(); hoverVid.style.display = 'none'; }
          });
        }
      }

      var dlBtn = card.querySelector('.ws-dl-btn');
      var qualSel = card.querySelector('.ws-qual-sel');
      if (dlBtn) {
        dlBtn.addEventListener('click', function () {
          if (dlBtn.disabled) return;
          dlBtn.disabled = true;
          dlBtn.textContent = dict.wsDownloading + ' 0%...';
          var monSel = document.getElementById('monitorSelect');
          var monIdx = parseInt((monSel && monSel.value) || '-1', 10);
          var chosenUrl = it.DownloadUrl;
          var chosenType = it.MediaType || 'video';
          if (qualSel && quals) {
            var qObj = quals[parseInt(qualSel.value, 10) || 0];
            if (qObj && qObj.Url) {
              chosenUrl = qObj.Url;
              chosenType = qObj.MediaType || chosenType;
            }
          }
          send('workshopDownload', {
            id: it.Id,
            title: it.Title,
            downloadUrl: chosenUrl,
            fallbackUrl: it.FallbackUrl || '',
            mediaType: chosenType,
            monitorIndex: isNaN(monIdx) ? -1 : monIdx
          });
        });
      }
      wsFrag.appendChild(card);
    });
    grid.appendChild(wsFrag);
  }

  var wsSearchInp = document.getElementById('wsSearchInput');
  var btnWsSearch = document.getElementById('btnWsSearch');
  if (btnWsSearch) btnWsSearch.addEventListener('click', function () {
    wsQuery = (wsSearchInp && wsSearchInp.value.trim()) || '';
    wsPage = 1;
    triggerWorkshopSearch();
  });
  if (wsSearchInp) wsSearchInp.addEventListener('keydown', function (e) {
    if (e.key === 'Enter') { wsQuery = wsSearchInp.value.trim(); wsPage = 1; triggerWorkshopSearch(); }
  });
  document.querySelectorAll('#wsTypeTabs .ws-type-btn').forEach(function (b) {
    b.addEventListener('click', function () {
      document.querySelectorAll('#wsTypeTabs .ws-type-btn').forEach(function (x) { x.classList.remove('active'); });
      b.classList.add('active');
      wsType = b.getAttribute('data-type') || 'live';
      wsSource = 'all';
      document.querySelectorAll('#wsSourcePills .filter-pill').forEach(function (p) {
        p.classList.toggle('active', p.getAttribute('data-src') === 'all');
      });
      syncWsSourcePills();
      wsPage = 1;
      triggerWorkshopSearch(true);
    });
  });
  document.querySelectorAll('#wsSourcePills .filter-pill').forEach(function (b) {
    b.addEventListener('click', function () {
      document.querySelectorAll('#wsSourcePills .filter-pill').forEach(function (x) { x.classList.remove('active'); });
      b.classList.add('active');
      wsSource = b.getAttribute('data-src') || 'all';
      wsPage = 1;
      triggerWorkshopSearch();
    });
  });
  document.querySelectorAll('#wsTopicPills .ws-topic').forEach(function (b) {
    b.addEventListener('click', function () {
      document.querySelectorAll('#wsTopicPills .ws-topic').forEach(function (x) { x.classList.remove('active'); });
      b.classList.add('active');
      wsQuery = b.getAttribute('data-q') || '';
      if (wsSearchInp) wsSearchInp.value = wsQuery;
      wsPage = 1;
      triggerWorkshopSearch();
    });
  });
  var wsQualFilterEl = document.getElementById('wsQualityFilter');
  if (wsQualFilterEl) wsQualFilterEl.addEventListener('change', function () {
    wsQuality = wsQualFilterEl.value || 'all';
    wsPage = 1;
    triggerWorkshopSearch();
  });
  var btnWsPrev = document.getElementById('btnWsPrevPage');
  if (btnWsPrev) btnWsPrev.addEventListener('click', function () { if (wsPage > 1) { wsPage--; triggerWorkshopSearch(true); } });
  var btnWsNext = document.getElementById('btnWsNextPage');
  if (btnWsNext) btnWsNext.addEventListener('click', function () { wsPage++; triggerWorkshopSearch(true); });
  var btnWsPrevBot = document.getElementById('btnWsPrevPageBot');
  if (btnWsPrevBot) btnWsPrevBot.addEventListener('click', function () { if (wsPage > 1) { wsPage--; triggerWorkshopSearch(true); } });
  var btnWsNextBot = document.getElementById('btnWsNextPageBot');
  if (btnWsNextBot) btnWsNextBot.addEventListener('click', function () { wsPage++; triggerWorkshopSearch(true); });

  document.getElementById('btnOpenCustomCatalog').addEventListener('click', function () {
    var url = document.getElementById('catalogCustomUrl').value.trim() || 'https://moewalls.com/';
    send('openCatalog', { url: url });
  });

  // Clock Studio real-time sync
  function readClockForm() {
    return {
      Enabled: document.getElementById('clkEnabled').checked,
      Style: document.getElementById('clkStyle').value,
      Font: document.getElementById('clkFont').value,
      FontSize: parseInt(document.getElementById('clkSize').value, 10) || 84,
      Position: document.getElementById('clkPosition').value,
      TextColor: document.getElementById('clkTextColor').value,
      GlowColor: document.getElementById('clkGlowColor').value,
      GlowStrength: parseInt(document.getElementById('clkGlow').value, 10) || 0,
      Opacity: parseInt(document.getElementById('clkOpacity').value, 10) || 95,
      Use24h: document.getElementById('clkUse24h').checked,
      ShowSeconds: document.getElementById('clkShowSeconds').checked,
      ShowDate: document.getElementById('clkShowDate').checked,
      GlassBackdrop: document.getElementById('clkGlassBg').checked,
      VisualizerEnabled: !!(document.getElementById('visEnabled') && document.getElementById('visEnabled').checked),
      VisualizerStyle: (document.getElementById('visStyle') && document.getElementById('visStyle').value) || 'bars',
      VisualizerColor: (document.getElementById('visColor') && document.getElementById('visColor').value) || '#38bdf8',
      VisualizerHeight: parseInt((document.getElementById('visHeight') && document.getElementById('visHeight').value) || '110', 10) || 110,
      VisualizerOpacity: parseInt((document.getElementById('visOpacity') && document.getElementById('visOpacity').value) || '80', 10) || 80,
      CursorEffect: (document.getElementById('curEffect') && document.getElementById('curEffect').value) || 'none',
      CursorColor: (document.getElementById('curColor') && document.getElementById('curColor').value) || '#38bdf8',
      SystemHudEnabled: !!(document.getElementById('sysHudEnabled') && document.getElementById('sysHudEnabled').checked),
      SystemHudPosition: (document.getElementById('sysHudPos') && document.getElementById('sysHudPos').value) || 'top-right',
      DimmerStrength: parseInt((document.getElementById('dimStrength') && document.getElementById('dimStrength').value) || '0', 10) || 0,
      AutoNightDimmer: !!(document.getElementById('dimAutoNight') && document.getElementById('dimAutoNight').checked),
      WarmNightFilter: !!(document.getElementById('dimWarmFilter') && document.getElementById('dimWarmFilter').checked),
      ShowGreeting: !!(document.getElementById('clkShowGreeting') && document.getElementById('clkShowGreeting').checked),
      CustomGreeting: (document.getElementById('clkCustomGreeting') && document.getElementById('clkCustomGreeting').value) || '',
      NowPlayingEnabled: !!(document.getElementById('npEnabled') && document.getElementById('npEnabled').checked),
      NowPlayingPosition: (document.getElementById('npPosition') && document.getElementById('npPosition').value) || 'bottom-left',
      NowPlayingStyle: (document.getElementById('npStyle') && document.getElementById('npStyle').value) || 'glass',
      NowPlayingScale: parseInt((document.getElementById('npScale') && document.getElementById('npScale').value) || '100', 10) || 100,
      NowPlayingOpacity: parseInt((document.getElementById('npOpacity') && document.getElementById('npOpacity').value) || '92', 10) || 92,
      NowPlayingShowEq: !(document.getElementById('npShowEq') && !document.getElementById('npShowEq').checked),
      NowPlayingShowSource: !(document.getElementById('npShowSource') && !document.getElementById('npShowSource').checked),
      NowPlayingTextColor: (document.getElementById('npTextColor') && document.getElementById('npTextColor').value) || '#f1f5f9',
      NowPlayingAccentColor: (document.getElementById('npAccentColor') && document.getElementById('npAccentColor').value) || '#38bdf8',
      NowPlayingX: parseFloat((document.getElementById('npX') && document.getElementById('npX').value) || '-1'),
      NowPlayingY: parseFloat((document.getElementById('npY') && document.getElementById('npY').value) || '-1'),
      WeatherEnabled: !!(document.getElementById('wthEnabled') && document.getElementById('wthEnabled').checked),
      WeatherCity: (document.getElementById('wthCity') && document.getElementById('wthCity').value) || '',
      WeatherPosition: (document.getElementById('wthPosition') && document.getElementById('wthPosition').value) || 'top-left',
      WeatherStyle: (document.getElementById('wthStyle') && document.getElementById('wthStyle').value) || 'pill',
      WeatherUnit: (document.getElementById('wthUnit') && document.getElementById('wthUnit').value) || 'C',
      WeatherScale: parseInt((document.getElementById('wthScale') && document.getElementById('wthScale').value) || '100', 10) || 100,
      WeatherOpacity: parseInt((document.getElementById('wthOpacity') && document.getElementById('wthOpacity').value) || '92', 10) || 92,
      WeatherShowDetails: !(document.getElementById('wthShowDetails') && !document.getElementById('wthShowDetails').checked),
      WeatherTextColor: (document.getElementById('wthTextColor') && document.getElementById('wthTextColor').value) || '#e0f2fe',
      WeatherAccentColor: (document.getElementById('wthAccentColor') && document.getElementById('wthAccentColor').value) || '#38bdf8',
      WeatherX: parseFloat((document.getElementById('wthX') && document.getElementById('wthX').value) || '-1'),
      WeatherY: parseFloat((document.getElementById('wthY') && document.getElementById('wthY').value) || '-1')
    };
  }

  function updateClockPreviewDom(c) {
    document.getElementById('clkSizeVal').textContent = c.FontSize + 'px';
    document.getElementById('clkGlowVal').textContent = c.GlowStrength + 'px';
    document.getElementById('clkOpacityVal').textContent = c.Opacity + '%';
    var vh = document.getElementById('visHeightVal'); if (vh) vh.textContent = (c.VisualizerHeight || 110) + 'px';
    var vo = document.getElementById('visOpacityVal'); if (vo) vo.textContent = (c.VisualizerOpacity || 80) + '%';
    var dm = document.getElementById('dimStrengthVal'); if (dm) dm.textContent = (c.DimmerStrength || 0) + '%';
    var nps = document.getElementById('npScaleVal'); if (nps) nps.textContent = (c.NowPlayingScale || 100) + '%';
    var npo = document.getElementById('npOpacityVal'); if (npo) npo.textContent = (c.NowPlayingOpacity || 92) + '%';
    var ws = document.getElementById('wthScaleVal'); if (ws) ws.textContent = (c.WeatherScale || 100) + '%';
    var wo = document.getElementById('wthOpacityVal'); if (wo) wo.textContent = (c.WeatherOpacity || 92) + '%';
    var autoLbl = getLangDict().autoVal || 'Auto';
    var npx = document.getElementById('npXVal'); if (npx) npx.textContent = (c.NowPlayingX >= 0 ? Math.round(c.NowPlayingX) + '%' : autoLbl);
    var npy = document.getElementById('npYVal'); if (npy) npy.textContent = (c.NowPlayingY >= 0 ? Math.round(c.NowPlayingY) + '%' : autoLbl);
    var wx = document.getElementById('wthXVal'); if (wx) wx.textContent = (c.WeatherX >= 0 ? Math.round(c.WeatherX) + '%' : autoLbl);
    var wy = document.getElementById('wthYVal'); if (wy) wy.textContent = (c.WeatherY >= 0 ? Math.round(c.WeatherY) + '%' : autoLbl);

    var box = document.getElementById('clockPreviewInner');
    var tEl = document.getElementById('clkPrevTime');
    var dEl = document.getElementById('clkPrevDate');
    box.style.opacity = c.Opacity / 100;
    box.style.fontFamily = c.Font + ', Segoe UI, sans-serif';
    box.style.color = c.TextColor;

    var useGlass = c.GlassBackdrop && (c.Style === 'glass' || c.Style === 'neon');
    if (useGlass) {
      box.style.padding = '16px 32px';
      box.style.borderRadius = '18px';
      box.style.background = c.Style === 'neon' ? 'rgba(5,8,17,0.55)' : 'rgba(255,255,255,0.06)';
      box.style.border = c.Style === 'neon' ? ('1.5px solid ' + c.GlowColor + '88') : '1px solid rgba(255,255,255,0.16)';
      box.style.boxShadow = c.Style === 'neon' ? ('0 0 ' + (c.GlowStrength + 8) + 'px ' + c.GlowColor + '44') : '0 12px 32px rgba(0,0,0,0.4)';
    } else {
      box.style.padding = '0'; box.style.background = 'transparent'; box.style.border = 'none'; box.style.boxShadow = 'none';
    }

    var scaledSz = Math.min(68, Math.max(26, Math.round(c.FontSize * 0.65)));
    tEl.style.fontSize = scaledSz + 'px';
    tEl.style.fontWeight = c.Style === 'poster' ? '800' : (c.Style === 'neon' ? '600' : '200');
    tEl.style.textShadow = c.GlowStrength > 0 ? ('0 0 ' + c.GlowStrength + 'px ' + c.GlowColor) : 'none';
    dEl.style.fontSize = Math.max(11, Math.round(scaledSz * 0.24)) + 'px';
    dEl.style.display = c.ShowDate ? 'block' : 'none';

    var now = new Date();
    var h = now.getHours();
    var suf = '';
    if (!c.Use24h) { suf = h >= 12 ? ' PM' : ' AM'; h = h % 12; if (h === 0) h = 12; }
    var p2 = function (n) { return n < 10 ? '0' + n : '' + n; };
    tEl.textContent = p2(h) + ':' + p2(now.getMinutes()) + (c.ShowSeconds ? ':' + p2(now.getSeconds()) : '') + suf;
    try {
      var lcode = (appState && appState.Settings && appState.Settings.Language) || 'ru';
      dEl.textContent = now.toLocaleDateString(I18N_LOCALE[lcode] || 'ru-RU', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
    } catch (e) {}
  }

  var pushClockToHost = createBridgeThrottler(function (cfg) {
    send('updateClock', { clock: cfg });
    try {
      var frame = document.getElementById('ambientPreview');
      if (frame && frame.contentWindow && frame.contentWindow.__auraUpdateClock) {
        frame.contentWindow.__auraUpdateClock(cfg);
      }
    } catch (e) {}
  }, 32);

  var pushClockDebounced = debounce(function (cfg) {
    pushClockToHost(cfg);
    pushClockToHost.flush();
  }, 180);

  var scheduleClockPreview = rafThrottle(function (cfg) {
    updateClockPreviewDom(cfg);
  });

  ['clkEnabled', 'clkStyle', 'clkFont', 'clkSize', 'clkPosition', 'clkTextColor', 'clkGlowColor', 'clkGlow', 'clkOpacity', 'clkUse24h', 'clkShowSeconds', 'clkShowDate', 'clkGlassBg', 'clkShowGreeting', 'clkCustomGreeting', 'visEnabled', 'visStyle', 'visColor', 'visHeight', 'visOpacity', 'curEffect', 'curColor', 'sysHudEnabled', 'sysHudPos', 'dimStrength', 'dimAutoNight', 'dimWarmFilter', 'npEnabled', 'npPosition', 'npStyle', 'npScale', 'npOpacity', 'npShowEq', 'npShowSource', 'npTextColor', 'npAccentColor', 'npX', 'npY', 'wthEnabled', 'wthCity', 'wthPosition', 'wthStyle', 'wthUnit', 'wthScale', 'wthOpacity', 'wthShowDetails', 'wthTextColor', 'wthAccentColor', 'wthX', 'wthY'].forEach(function (id) {
    var el = document.getElementById(id);
    if (!el) return;
    var isContinuous = (el.type === 'range' || el.type === 'color');
    var isText = (el.type === 'text');
    var evt = (isContinuous || isText) ? 'input' : 'change';
    el.addEventListener(evt, function () {
      if (id === 'npPosition') {
        var nxEl = document.getElementById('npX'); if (nxEl) nxEl.value = '-1';
        var nyEl = document.getElementById('npY'); if (nyEl) nyEl.value = '-1';
      } else if (id === 'wthPosition') {
        var wxEl = document.getElementById('wthX'); if (wxEl) wxEl.value = '-1';
        var wyEl = document.getElementById('wthY'); if (wyEl) wyEl.value = '-1';
      }
      var cfg = readClockForm();
      if (appState && appState.Settings) appState.Settings.Clock = cfg;
      if (isContinuous) {
        scheduleClockPreview(cfg);
        pushClockToHost(cfg);
      } else if (isText) {
        scheduleClockPreview(cfg);
        pushClockDebounced(cfg);
      } else {
        updateClockPreviewDom(cfg);
        pushClockToHost(cfg);
        pushClockToHost.flush();
      }
    });
    if (isContinuous) {
      el.addEventListener('change', function () {
        var cfg = readClockForm();
        if (appState && appState.Settings) appState.Settings.Clock = cfg;
        updateClockPreviewDom(cfg);
        pushClockToHost(cfg);
        pushClockToHost.flush();
      });
    }
  });

  setInterval(function () {
    if (document.getElementById('tab-clock').classList.contains('active')) {
      updateClockPreviewDom(readClockForm());
    }
  }, 1000);

  // 1-Click Clock Studio Presets
  var CLK_PRESETS = {
    lockscreen: { Enabled: true, Style: 'minimal', Font: 'Segoe UI', FontSize: 98, Position: 'top-center', TextColor: '#ffffff', GlowColor: '#38bdf8', GlowStrength: 8, Opacity: 95, Use24h: true, ShowSeconds: false, ShowDate: true, GlassBackdrop: false },
    glasshud:   { Enabled: true, Style: 'glass',   Font: 'Segoe UI', FontSize: 84, Position: 'center',     TextColor: '#ffffff', GlowColor: '#38bdf8', GlowStrength: 16, Opacity: 95, Use24h: true, ShowSeconds: true,  ShowDate: true, GlassBackdrop: true },
    cybermono:  { Enabled: true, Style: 'neon',    Font: 'Cascadia Mono', FontSize: 70, Position: 'bottom-left', TextColor: '#e0f2fe', GlowColor: '#38bdf8', GlowStrength: 24, Opacity: 95, Use24h: true, ShowSeconds: true, ShowDate: true, GlassBackdrop: true },
    poster:     { Enabled: true, Style: 'poster',  Font: 'Impact',   FontSize: 126, Position: 'center',    TextColor: '#ffffff', GlowColor: '#000000', GlowStrength: 0, Opacity: 72, Use24h: true, ShowSeconds: false, ShowDate: true, GlassBackdrop: false },
    corner:     { Enabled: true, Style: 'minimal', Font: 'Segoe UI', FontSize: 54, Position: 'top-right',  TextColor: '#f8fafc', GlowColor: '#38bdf8', GlowStrength: 6, Opacity: 88, Use24h: true, ShowSeconds: false, ShowDate: false, GlassBackdrop: false }
  };
  document.querySelectorAll('#clkPresets .grade-pill').forEach(function (btn) {
    btn.addEventListener('click', function () {
      var preset = CLK_PRESETS[btn.getAttribute('data-preset')];
      if (!preset) return;
      if (appState && appState.Settings) appState.Settings.Clock = Object.assign({}, preset);
      renderClockStudio();
      send('updateClock', { clock: preset });
      showToast('Пресет часов: ' + btn.textContent);
    });
  });

  // Navigation tabs + Liquid Gliding Pill Indicator
  var navButtons = Array.prototype.slice.call(document.querySelectorAll('.nav-item'));
  var navGlider = document.getElementById('navGlider');
  function moveNavGlider(btn) {
    if (!navGlider) return;
    if (!btn || btn.offsetParent === null) {
      navGlider.style.opacity = '0';
      return;
    }
    navGlider.style.opacity = '1';
    navGlider.style.transform = 'translateY(' + btn.offsetTop + 'px)';
  }
  navButtons.forEach(function (btn) {
    btn.addEventListener('click', function () {
      navButtons.forEach(function (b) { b.classList.remove('active'); });
      document.querySelectorAll('.tab-panel').forEach(function (p) { p.classList.remove('active'); });
      btn.classList.add('active');
      moveNavGlider(btn);
      var panel = document.getElementById('tab-' + btn.dataset.tab);
      if (panel) panel.classList.add('active');
      var ambVid = document.getElementById('ambientVideo');
      if (ambVid && ambVid.style.display !== 'none') {
        if (btn.dataset.tab === 'catalog') ambVid.pause();
        else if (!uiHidden) ambVid.play().catch(function () {});
      }
      if (btn.dataset.tab === 'catalog' && !wsLoadedOnce) {
        triggerWorkshopSearch();
      }
      send('uiTabChanged', { tab: btn.dataset.tab });
      if (btn.dataset.tab === 'converter') send('converterInit');
      if (panel && typeof syncRangesIn === 'function') syncRangesIn(panel);
    });
  });

  // Frameless Glass Window Drag, 8-Direction Resize & Controls
  var topbarEl = document.querySelector('.topbar');
  if (topbarEl) {
    topbarEl.addEventListener('mousedown', function (e) {
      if (e.button !== 0) return;
      if (e.target.closest('button, select, input, a, .hud-chip-btn')) return;
      e.preventDefault();
      send('winDrag');
    });
    topbarEl.addEventListener('dblclick', function (e) {
      if (e.target.closest('button, select, input, a, .hud-chip-btn')) return;
      send('winMax');
    });
  }
  document.querySelectorAll('.win-resizer').forEach(function (el) {
    el.addEventListener('mousedown', function (e) {
      if (e.button !== 0) return;
      e.preventDefault();
      var ht = parseInt(el.getAttribute('data-ht'), 10);
      if (ht >= 10 && ht <= 17) send('winResize', { ht: ht });
    });
  });
  var btnWinMin = document.getElementById('btnWinMin');
  if (btnWinMin) btnWinMin.addEventListener('click', function () { send('winMin'); });
  var btnWinMax = document.getElementById('btnWinMax');
  if (btnWinMax) btnWinMax.addEventListener('click', function () { send('winMax'); });
  var btnWinClose = document.getElementById('btnWinClose');
  if (btnWinClose) btnWinClose.addEventListener('click', function () { send('winClose'); });
  var btnExitAppTop = document.getElementById('btnExitAppTop');
  if (btnExitAppTop) btnExitAppTop.addEventListener('click', function () { send('exitApp'); });
  var btnExitAppSettings = document.getElementById('btnExitAppSettings');
  if (btnExitAppSettings) btnExitAppSettings.addEventListener('click', function () { send('exitApp'); });

  // Topbar actions (unified + Add dropdown menu)
  var btnAddMenu = document.getElementById('btnAddMenu');
  var addDropdown = document.getElementById('addDropdown');
  if (btnAddMenu && addDropdown) {
    btnAddMenu.addEventListener('click', function (ev) {
      ev.stopPropagation();
      addDropdown.style.display = addDropdown.style.display === 'flex' ? 'none' : 'flex';
    });
    document.addEventListener('click', function () {
      if (addDropdown.style.display === 'flex') addDropdown.style.display = 'none';
    });
  }
  var btnImportFileEl = document.getElementById('btnImportFile');
  if (btnImportFileEl) btnImportFileEl.addEventListener('click', function () { if (addDropdown) addDropdown.style.display = 'none'; send('importFiles'); });
  var btnImportFolderTop = document.getElementById('btnImportFolderTop');
  if (btnImportFolderTop) btnImportFolderTop.addEventListener('click', function () { if (addDropdown) addDropdown.style.display = 'none'; send('importFolder'); });
  var btnPauseEl = document.getElementById('btnPause');
  if (btnPauseEl) btnPauseEl.addEventListener('click', function () {
    if (appState && appState.Settings) {
      appState.Settings.GlobalPause = !appState.Settings.GlobalPause;
      applyPauseUiState(appState.Settings.GlobalPause);
    }
    send('togglePause');
  });
  var btnMuteEl = document.getElementById('btnMute');
  if (btnMuteEl) btnMuteEl.addEventListener('click', function () {
    if (appState && appState.Settings) {
      appState.Settings.GlobalMute = !appState.Settings.GlobalMute;
      applyMuteUiState(appState.Settings.GlobalMute);
    }
    send('toggleMute');
  });
  var btnReattachEl = document.getElementById('btnReattach');
  if (btnReattachEl) btnReattachEl.addEventListener('click', function () { send('reattach'); showToast(getLangDict().btnReattach || 'Layer reattached'); });
  document.getElementById('btnCheckUpdate').addEventListener('click', function () {
    document.getElementById('updateStatusText').textContent = 'Проверка обновлений...';
    send('checkUpdate');
  });
  document.getElementById('btnLocalUpdate').addEventListener('click', function () {
    document.getElementById('updateStatusText').textContent = 'Проверка и установка обновления...';
    send('smartUpdate');
  });
  document.getElementById('btnRemoteUpdate').addEventListener('click', function () {
    if (pendingRemoteUrl) send('applyUrlUpdate', { url: pendingRemoteUrl });
  });

  // URL Modal
  var urlModalEl = document.getElementById('urlModal');
  document.getElementById('btnImportUrl').addEventListener('click', function () {
    if (addDropdown) addDropdown.style.display = 'none';
    if (urlModalEl) urlModalEl.style.display = 'flex';
    var urlIn = document.getElementById('urlTitle') || document.getElementById('urlAddress');
    if (urlIn) requestAnimationFrame(function () { urlIn.focus(); });
  });
  if (urlModalEl) {
    urlModalEl.addEventListener('click', function (ev) {
      if (ev.target === urlModalEl) urlModalEl.style.display = 'none';
    });
  }
  document.getElementById('btnCancelUrl').addEventListener('click', function () {
    document.getElementById('urlModal').style.display = 'none';
  });
  document.getElementById('btnConfirmUrl').addEventListener('click', function () {
    var title = document.getElementById('urlTitle').value.trim();
    var url = document.getElementById('urlAddress').value.trim();
    if (url) {
      send('importUrl', { title: title, url: url });
      document.getElementById('urlModal').style.display = 'none';
      document.getElementById('urlTitle').value = '';
      document.getElementById('urlAddress').value = '';
      showToast('URL-обои добавлены');
    }
  });

  var debouncedRenderGrid = debounce(renderGrid, 100);
  document.getElementById('searchInput').addEventListener('input', debouncedRenderGrid);
  var sortSelectEl = document.getElementById('sortSelect');
  try {
    var savedSort = localStorage.getItem('aurawall_sort_mode');
    if (savedSort && sortSelectEl) sortSelectEl.value = savedSort;
  } catch (e) {}
  if (sortSelectEl) {
    sortSelectEl.addEventListener('change', function () {
      try { localStorage.setItem('aurawall_sort_mode', sortSelectEl.value); } catch (e) {}
      renderGrid();
    });
  }

  // Library Grid Density Switcher (S / M / L)
  function applyGridDensity(sz) {
    var g = document.getElementById('wallpaperGrid');
    if (!g) return;
    g.classList.remove('grid-sm', 'grid-lg');
    if (sz === 'sm') g.classList.add('grid-sm');
    else if (sz === 'lg') g.classList.add('grid-lg');
    document.querySelectorAll('.density-btn').forEach(function (b) {
      b.classList.toggle('active', b.getAttribute('data-size') === sz);
    });
    try { localStorage.setItem('aurawall_grid_density', sz); } catch (e) {}
  }
  document.querySelectorAll('.density-btn').forEach(function (b) {
    b.addEventListener('click', function () { applyGridDensity(b.getAttribute('data-size')); });
  });
  try {
    var savedDens = localStorage.getItem('aurawall_grid_density');
    if (savedDens) applyGridDensity(savedDens);
  } catch (e) {}

  // Inspector Apply / Delete
  document.getElementById('btnApplySelected').addEventListener('click', function () {
    if (!selectedWpId) return;
    var monIdx = parseInt(document.getElementById('monitorSelect').value, 10);
    var resolvedMon = isNaN(monIdx) ? -1 : monIdx;
    applyWallpaperOptimistic(selectedWpId, resolvedMon);
    send('applyWallpaper', { wallpaperId: selectedWpId, monitorIndex: resolvedMon });
    showToast('Обои применены на рабочий стол');
  });
  document.getElementById('btnDeleteSelected').addEventListener('click', function () {
    if (!selectedWpId) return;
    send('deleteWallpaper', { id: selectedWpId });
    selectedWpId = null;
    renderInspector(true);
    showToast('Удалено из библиотеки');
  });
  document.getElementById('btnResetParams').addEventListener('click', function () {
    if (!selectedWpId) return;
    lastInspSig = '';
    send('resetParams', { id: selectedWpId });
    showToast('Параметры сброшены');
  });
  document.getElementById('btnRevealFile').addEventListener('click', function () {
    if (!selectedWpId) return;
    send('revealFile', { id: selectedWpId });
  });
  document.getElementById('btnSnapshot').addEventListener('click', function () {
    send('captureSnapshot');
  });
  var btnAiUpscale4k = document.getElementById('btnAiUpscale4k');
  if (btnAiUpscale4k) {
    btnAiUpscale4k.addEventListener('click', function () {
      if (!selectedWpId || btnAiUpscale4k.disabled) return;
      var mdlEl = document.getElementById('aiUpscaleModel');
      var resEl = document.getElementById('aiUpscaleRes');
      var monEl = document.getElementById('monitorSelect');
      var monIdx = parseInt((monEl && monEl.value) || '-1', 10);
      btnAiUpscale4k.disabled = true;
      btnAiUpscale4k.textContent = getLangDict().aiUpscaling || 'AI...';
      send('aiUpscale4k', {
        id: selectedWpId,
        model: (mdlEl && mdlEl.value) || 'realesrgan-x4plus-anime',
        resolution: (resEl && resEl.value) || '3840x2160',
        monitorIndex: isNaN(monIdx) ? -1 : monIdx
      });
    });
  }
  document.getElementById('btnRenameWp').addEventListener('click', function () {
    if (!selectedWpId || !appState) return;
    var wp = (appState.Library || []).find(function (x) { return x.Id === selectedWpId; });
    if (!wp) return;
    var next = prompt('Новое название обоев:', wp.Title || '');
    if (next && next.trim()) {
      send('renameWallpaper', { id: selectedWpId, title: next.trim() });
      showToast('Переименовано: ' + next.trim());
    }
  });
  document.getElementById('btnExportBackup').addEventListener('click', function () { send('exportBackup'); });
  document.getElementById('btnImportBackup').addEventListener('click', function () { send('importBackup'); });
  document.getElementById('btnClearCache').addEventListener('click', function () { send('clearCache'); });
  document.getElementById('btnImportFolder').addEventListener('click', function () { send('importFolder'); });
  document.getElementById('btnPruneMissing').addEventListener('click', function () { send('pruneMissing'); });
  document.getElementById('btnOpenDataDir').addEventListener('click', function () { send('openDataDir'); });

  // Procedural WebAudio Ambient Focus Soundscapes (zero external files)
  var ambCtx = null, ambGain = null, ambNodes = [];
  function stopAmbientSound() {
    ambNodes.forEach(function (n) { try { n.stop && n.stop(); n.disconnect && n.disconnect(); } catch (e) {} });
    ambNodes = [];
  }
  function startAmbientSound(mode) {
    stopAmbientSound();
    if (!mode || mode === 'off') return;
    try {
      if (!ambCtx) ambCtx = new (window.AudioContext || window.webkitAudioContext)();
      if (ambCtx.state === 'suspended') ambCtx.resume();
      ambGain = ambCtx.createGain();
      var vol = (parseInt(document.getElementById('ambientSoundVol').value, 10) || 35) / 100;
      ambGain.gain.value = vol * 0.28;
      ambGain.connect(ambCtx.destination);
      ambNodes.push(ambGain);

      if (mode === 'rain' || mode === 'brown') {
        var bufLen = ambCtx.sampleRate * 2;
        var buf = ambCtx.createBuffer(1, bufLen, ambCtx.sampleRate);
        var data = buf.getChannelData(0);
        var last = 0;
        for (var i = 0; i < bufLen; i++) {
          var white = Math.random() * 2 - 1;
          last = (last + (mode === 'brown' ? 0.02 : 0.08) * white) / (mode === 'brown' ? 1.02 : 1.08);
          data[i] = last * (mode === 'brown' ? 3.2 : 1.8);
        }
        var src = ambCtx.createBufferSource();
        src.buffer = buf; src.loop = true;
        var flt = ambCtx.createBiquadFilter();
        flt.type = mode === 'rain' ? 'bandpass' : 'lowpass';
        flt.frequency.value = mode === 'rain' ? 950 : 320;
        src.connect(flt); flt.connect(ambGain);
        src.start();
        ambNodes.push(src, flt);
      } else if (mode === 'space') {
        [55, 82.41, 110.2].forEach(function (freq) {
          var osc = ambCtx.createOscillator();
          osc.type = 'sine'; osc.frequency.value = freq;
          var g = ambCtx.createGain(); g.gain.value = 0.25;
          osc.connect(g); g.connect(ambGain);
          osc.start();
          ambNodes.push(osc, g);
        });
      }
    } catch (e) {}
  }
  document.getElementById('ambientSoundSelect').addEventListener('change', function (e) {
    startAmbientSound(e.target.value);
    showToast(e.target.value === 'off' ? 'Амбиент выключен' : 'Амбиент включён');
  });
  document.getElementById('ambientSoundVol').addEventListener('input', function (e) {
    document.getElementById('ambientVolVal').textContent = e.target.value + '%';
    if (ambGain) ambGain.gain.value = (parseInt(e.target.value, 10) / 100) * 0.28;
  });

  // Editor
  document.getElementById('sceneCode').value = starterSceneTemplate;
  document.getElementById('scenePreviewFrame').srcdoc = starterSceneTemplate;

  document.getElementById('btnPreviewScene').addEventListener('click', function () {
    document.getElementById('scenePreviewFrame').srcdoc = document.getElementById('sceneCode').value;
    showToast('Предпросмотр обновлён');
  });
  document.getElementById('btnToggleCode').addEventListener('click', function () {
    var ed = document.getElementById('sceneCode');
    ed.style.display = ed.style.display === 'none' ? 'block' : 'none';
  });
  var editorDebounce = null;
  document.getElementById('sceneCode').addEventListener('input', function () {
    if (editorDebounce) clearTimeout(editorDebounce);
    editorDebounce = setTimeout(function () {
      document.getElementById('scenePreviewFrame').srcdoc = document.getElementById('sceneCode').value;
    }, 550);
  });

  // Glass Right-Click Context Menu for Wallpaper Cards
  var ctxTargetWp = null;
  var ctxMenu = document.getElementById('ctxMenu');
  function hideCtxMenu() { if (ctxMenu) ctxMenu.style.display = 'none'; }
  window.addEventListener('click', hideCtxMenu);
  window.addEventListener('blur', hideCtxMenu);
  window.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') {
      hideCtxMenu();
      if (addDropdown && addDropdown.style.display === 'flex') addDropdown.style.display = 'none';
      if (urlModalEl && urlModalEl.style.display === 'flex') urlModalEl.style.display = 'none';
      var dm = document.getElementById('donateModal');
      if (dm && dm.style.display === 'flex') dm.style.display = 'none';
    }
  });

  // Auto-sync luminous progress fill (--range-pct) on range sliders (scoped for zero full-doc scan)
  function syncRangeFill(el) {
    if (!el || el.type !== 'range') return;
    var min = parseFloat(el.min); if (isNaN(min)) min = 0;
    var max = parseFloat(el.max); if (isNaN(max)) max = 100;
    var val = parseFloat(el.value); if (isNaN(val)) val = min;
    var pct = max > min ? Math.max(0, Math.min(100, ((val - min) / (max - min)) * 100)) : 0;
    el.style.setProperty('--range-pct', pct.toFixed(1) + '%');
  }
  function syncRangesIn(root) {
    var scope = root || document;
    scope.querySelectorAll('input[type="range"]').forEach(syncRangeFill);
  }
  function syncAllRanges() {
    syncRangesIn(document);
  }
  document.addEventListener('input', function (e) {
    if (e.target && e.target.type === 'range') syncRangeFill(e.target);
  });
  document.addEventListener('change', function (e) {
    if (e.target && e.target.type === 'range') syncRangeFill(e.target);
  });
  requestAnimationFrame(syncAllRanges);

  ctxMenu.querySelectorAll('.ctx-item').forEach(function (btn) {
    btn.addEventListener('click', function (ev) {
      ev.stopPropagation();
      if (!ctxTargetWp) return;
      var w = ctxTargetWp;
      var act = btn.getAttribute('data-act');
      hideCtxMenu();
      if (act === 'apply') {
        var monIdx = parseInt(document.getElementById('monitorSelect').value, 10);
        var resolvedMon = isNaN(monIdx) ? -1 : monIdx;
        applyWallpaperOptimistic(w.Id, resolvedMon);
        send('applyWallpaper', { wallpaperId: w.Id, monitorIndex: resolvedMon });
        showToast('Применено: ' + w.Title);
      } else if (act === 'fav') {
        w.IsFavorite = !w.IsFavorite;
        patchGridStateInPlace();
        send('toggleFavorite', { id: w.Id });
      } else if (act === 'rename') {
        var next = prompt('Новое название обоев:', w.Title || '');
        if (next && next.trim()) send('renameWallpaper', { id: w.Id, title: next.trim() });
      } else if (act === 'reset') {
        lastInspSig = '';
        send('resetParams', { id: w.Id });
        showToast('Параметры сброшены');
      } else if (act === 'reveal') {
        send('revealFile', { id: w.Id });
      } else if (act === 'delete') {
        send('deleteWallpaper', { id: w.Id });
        if (selectedWpId === w.Id) { selectedWpId = null; renderInspector(true); }
      }
    });
  });
  document.getElementById('btnSaveScene').addEventListener('click', function () {
    send('saveScene', {
      id: editingSceneId,
      title: document.getElementById('sceneTitle').value.trim() || 'Моя сцена',
      html: document.getElementById('sceneCode').value
    });
    showToast('Сцена сохранена и применена');
  });
  document.getElementById('sceneTemplateSelect').addEventListener('change', function (e) {
    var val = e.target.value;
    if (!val) {
      editingSceneId = '';
      document.getElementById('sceneTitle').value = 'Моя интерактивная сцена';
      document.getElementById('sceneCode').value = starterSceneTemplate;
      document.getElementById('scenePreviewFrame').srcdoc = starterSceneTemplate;
    } else {
      send('loadSceneCode', { id: val });
    }
  });

  // Playlists
  document.getElementById('btnSavePlaylist').addEventListener('click', function () {
    if (!appState) return;
    var pl = appState.Playlists[0] || { Id: 'pl_default', WallpaperIds: [] };
    pl.Name = document.getElementById('plName').value.trim() || 'Плейлист';
    pl.IntervalSeconds = parseInt(document.getElementById('plInterval').value, 10) || 180;
    pl.Shuffle = document.getElementById('plShuffle').checked;
    var checked = [];
    document.querySelectorAll('.pl-wp-check:checked').forEach(function (cb) { checked.push(cb.value); });
    pl.WallpaperIds = checked;

    var s = Object.assign({}, appState.Settings);
    s.PlaylistEnabled = document.getElementById('plEnabled').checked;
    s.ActivePlaylistId = pl.Id;

    send('savePlaylist', { playlist: pl });
    send('updateSettings', { settings: s });
    showToast('Плейлист сохранён');
  });

  document.getElementById('btnSaveDayNight').addEventListener('click', function () {
    if (!appState) return;
    var s = Object.assign({}, appState.Settings);
    s.DayNight = {
      Enabled: document.getElementById('dnEnabled').checked,
      DayStartHour: Math.max(0, Math.min(23, parseInt(document.getElementById('dnDayHour').value, 10) || 7)),
      NightStartHour: Math.max(0, Math.min(23, parseInt(document.getElementById('dnNightHour').value, 10) || 20)),
      DayWallpaperId: document.getElementById('dnDayWp').value || '',
      NightWallpaperId: document.getElementById('dnNightWp').value || ''
    };
    send('updateSettings', { settings: s });
    showToast('Расписание День/Ночь сохранено');
  });

  // Settings
  document.getElementById('setAudioSens').addEventListener('input', function (e) {
    document.getElementById('setAudioSensVal').textContent = parseFloat(e.target.value).toFixed(1);
  });
  document.getElementById('btnSaveSettings').addEventListener('click', function () {
    if (!appState) return;
    var s = Object.assign({}, appState.Settings);
    s.FullscreenAction = document.getElementById('setFullscreen').value;
    s.FpsLimit = parseInt(document.getElementById('setFps').value, 10);
    s.PauseOnMaximized = document.getElementById('setPauseMax').checked;
    s.PauseOnBattery = document.getElementById('setPauseBattery').checked;
    s.AudioReactiveEnabled = document.getElementById('setAudioEnabled').checked;
    s.AudioSensitivity = parseFloat(document.getElementById('setAudioSens').value);
    s.SpanMonitors = document.getElementById('setSpanMonitors').checked;
    s.StartWithWindows = document.getElementById('setAutostart').checked;
    s.StartMinimized = document.getElementById('setMinimized').checked;
    s.GlobalHotkeysEnabled = document.getElementById('setGlobalHotkeys').checked;
    s.UpdateSourceDir = document.getElementById('setUpdateSource').value.trim();
    s.UpdateManifestUrl = document.getElementById('setUpdateUrl').value.trim();
    s.AutoUpdateEnabled = !!(document.getElementById('setAutoUpdate') && document.getElementById('setAutoUpdate').checked);
    s.Language = document.getElementById('setLanguage').value || 'ru';
    s.UiTheme = document.getElementById('setUiTheme').value || 'violet';
    s.TransitionStyle = document.getElementById('setTransitionStyle').value || 'cinematic';
    var icEl = document.getElementById('setIdleCinema');
    s.IdleCinemaMinutes = icEl ? (parseInt(icEl.value, 10) || 0) : 0;
    applyLanguage(s.Language);
    applyUiTheme(s.UiTheme);
    send('updateSettings', { settings: s });
    showToast(getLangDict().toastSaved);
  });

  document.getElementById('setUiTheme').addEventListener('change', function (e) {
    var theme = e.target.value;
    applyUiTheme(theme);
    if (appState && appState.Settings) {
      appState.Settings.UiTheme = theme;
      send('updateSettings', { settings: Object.assign({}, appState.Settings, { UiTheme: theme }) });
      showToast(getLangDict().toastTheme || 'Тема обновлена');
    }
  });

  document.getElementById('setTransitionStyle').addEventListener('change', function (e) {
    var tr = e.target.value || 'cinematic';
    if (appState && appState.Settings) {
      appState.Settings.TransitionStyle = tr;
      send('updateSettings', { settings: Object.assign({}, appState.Settings, { TransitionStyle: tr }) });
      showToast(getLangDict().toastTransition || 'Анимация перехода обновлена');
    }
  });

  document.getElementById('setAutostart').addEventListener('change', function (e) {
    var enabled = !!e.target.checked;
    if (appState && appState.Settings) {
      appState.Settings.StartWithWindows = enabled;
      send('updateSettings', { settings: Object.assign({}, appState.Settings, { StartWithWindows: enabled }) });
      showToast(getLangDict().toastSaved);
    }
  });

  document.getElementById('setLanguage').addEventListener('change', function (e) {
    var lang = e.target.value;
    if (appState && appState.Settings) {
      appState.Settings.Language = lang;
      var s = Object.assign({}, appState.Settings, { Language: lang });
      applyLanguage(lang, true);
      lastMonitorStripSig = '';
      lastCatsSig = '';
      lastGridSig = '';
      lastInspSig = '';
      lastEditorTplSig = '';
      lastPlaylistsSig = '';
      renderMonitorStrip();
      renderCategories();
      renderGrid();
      renderInspector(true);
      renderEditorTemplates();
      renderPlaylists();
      updateClockPreviewDom(readClockForm());
      send('updateSettings', { settings: s });
      showToast((I18N[lang] || I18N.ru).toastSaved);
    } else {
      applyLanguage(lang, true);
    }
  });

  // Message handler from C#
  if (window.chrome && window.chrome.webview) {
    window.chrome.webview.addEventListener('message', function (event) {
      var data = event.data;
      if (!data) return;
      if (data.type === 'themeChanged') {
        var tk = data.uiTheme || (data.theme && data.theme.key) || 'violet';
        if (appState && appState.Settings) {
          appState.Settings.UiTheme = tk;
          if (data.dockAccent && appState.Settings.DesktopShell && appState.Settings.DesktopShell.Dock) {
            appState.Settings.DesktopShell.Dock.AccentColor = data.dockAccent;
            var dockAccEl = document.getElementById('shDockAccent');
            if (dockAccEl) dockAccEl.value = data.dockAccent;
          }
        }
        var selTheme = document.getElementById('setUiTheme');
        if (selTheme && selTheme.value !== tk) selTheme.value = tk;
        applyUiTheme(tk, data.theme);
        return;
      }
      if (data.type === 'thumbReady') {
        if (data.id && data.url) {
          thumbUrls[data.id] = data.url;
          thumbCapturedSet[data.id] = true;
          applyCardThumbInPlace(data.id, data.url);
        }
        return;
      }
      if (data.type === 'state') {
        appState = data.state;
        monitors = data.monitors || [];
        fileSizes = data.fileSizes || {};
        previewUrls = data.previewUrls || {};
        if (data.thumbUrls) {
          Object.keys(data.thumbUrls).forEach(function (k) {
            if (data.thumbUrls[k]) {
              thumbUrls[k] = data.thumbUrls[k];
              thumbCapturedSet[k] = true;
            }
          });
        }
        if (data.theme) {
          applyUiTheme((appState && appState.Settings && appState.Settings.UiTheme) || data.theme.key || 'violet', data.theme);
        }
        if (data.version) {
          var vStr = String(data.version);
          var dispVer = /^beta-/i.test(vStr) ? ('BETA ' + vStr.slice(5)) : ('v' + vStr);
          document.getElementById('appVersionBadge').textContent = dispVer;
          var updPill = document.getElementById('updatesCurrentBadge');
          if (updPill) updPill.textContent = dispVer;
        }
        if (!selectedWpId && appState.Library && appState.Library.length > 0) {
          var firstActive = (appState.Settings && appState.Settings.MonitorWallpapers && appState.Settings.MonitorWallpapers['0']) || appState.Library[0].Id;
          selectedWpId = firstActive;
        }
        renderAll();
        dismissBootSplash();
      } else if (data.type === 'updateStatus' && data.result) {
        var r = data.result;
        document.getElementById('updateStatusText').textContent = r.Message || ('Версия ' + r.CurrentVersion);
        pendingRemoteUrl = r.DownloadUrl || '';
        window.__pendingUpdateVer = r.LatestVersion || '';
        var showUpd = !!(r.HasUpdate && pendingRemoteUrl);
        document.getElementById('btnRemoteUpdate').style.display = showUpd ? 'inline-block' : 'none';
        var bSnz = document.getElementById('btnSnoozeUpdate');
        var bSkp = document.getElementById('btnSkipUpdate');
        if (bSnz) bSnz.style.display = showUpd ? 'inline-block' : 'none';
        if (bSkp) bSkp.style.display = showUpd ? 'inline-block' : 'none';
        if (r.HasUpdate) showToast(r.Message || 'Доступно обновление!');
      } else if (data.type === 'updateProgress') {
        document.getElementById('updateStatusText').textContent = data.message || 'Обновление...';
        showToast(data.message || 'Обновление...');
      } else if (data.type === 'updateError') {
        document.getElementById('updateStatusText').textContent = 'Ошибка: ' + (data.message || '');
        showToast('Ошибка обновления: ' + (data.message || ''));
      } else if (data.type === 'sceneCode') {
        editingSceneId = data.id || '';
        document.getElementById('sceneTitle').value = data.title || 'Сцена';
        document.getElementById('sceneCode').value = data.html || starterSceneTemplate;
        document.getElementById('scenePreviewFrame').srcdoc = document.getElementById('sceneCode').value;
      } else if (data.type === 'toast' && data.message) {
        showToast(data.message);
      } else if (data.type === 'converterEngines') {
        renderConverterEngines(data.engines || [], data.totalFormats || 250);
      } else if (data.type === 'converterInspected') {
        renderConverterInspected(data.files || [], data.targets || []);
      } else if (data.type === 'converterQueue') {
        renderConverterQueue(data.jobs || []);
      } else if (data.type === 'localAiProgress') {
        var stEl = document.getElementById('convLocalAiStatus');
        if (stEl) {
          stEl.style.color = data.pct < 0 ? '#f43f5e' : (data.pct >= 100 ? '#34d399' : 'var(--neon-cyan)');
          stEl.textContent = (data.pct >= 0 && data.pct < 100 ? ('[' + data.pct + '%] ') : '') + (data.detail || '');
        }
        if (data.pct >= 100 || data.pct < 0) showToast(data.detail || 'Done');
      } else if (data.type === 'cursorsInstalled') {
        renderLocalCursors(data.packs || [], data.activeId || '', data.cursorSize || 32);
      } else if (data.type === 'cursorsOnlineResults') {
        renderOnlineCursors(data.packs || [], data.query || '');
      } else if (data.type === 'converterDomains') {
        var disList = (data.disabled || []).map(function (d) { return String(d).toLowerCase(); });
        document.querySelectorAll('.conv-dom-pill').forEach(function (btn) {
          var dm = (btn.getAttribute('data-domain') || '').toLowerCase();
          var off = disList.indexOf(dm) >= 0;
          btn.classList.toggle('active', !off);
          btn.style.opacity = off ? '0.42' : '1';
        });
      } else if (data.type === 'converterPresetImported' && data.preset) {
        var pr = data.preset;
        var qEl = document.getElementById('convQuality');
        var qvEl = document.getElementById('convQualVal');
        if (qEl && pr.Quality) { qEl.value = pr.Quality; if (qvEl) qvEl.textContent = pr.Quality + '%'; }
        var mwEl = document.getElementById('convMaxWidth');
        if (mwEl && pr.MaxWidth !== undefined) mwEl.value = pr.MaxWidth;
        var pdEl = document.getElementById('convPreserveDate');
        if (pdEl && pr.PreserveModifiedDate !== undefined) pdEl.checked = !!pr.PreserveModifiedDate;
        var trEl = document.getElementById('convMoveTrash');
        if (trEl && pr.MoveOriginalToTrash !== undefined) trEl.checked = !!pr.MoveOriginalToTrash;
        showToast('✓ Preset imported & validated');
      } else if (data.type === 'switchTab' && data.tab) {
        var tbBtn = document.querySelector('.nav-item[data-tab="' + data.tab + '"]');
        if (tbBtn) tbBtn.click();
      } else if (data.type === 'telemetry') {
        var ramEl = document.getElementById('hudRam');
        if (ramEl && data.ramMb !== undefined) ramEl.textContent = data.ramMb + ' MB';
        var peakBar = document.getElementById('audioPeakBar');
        if (peakBar && data.audioPeak !== undefined) {
          peakBar.style.transform = 'scaleX(' + Math.max(0, Math.min(1, data.audioPeak)).toFixed(3) + ')';
        }
        var stTrack = document.getElementById('studioNpTrack');
        var stSrc = document.getElementById('studioNpSrc');
        var d = getLangDict();
        if (stTrack && data.track !== undefined) {
          stTrack.textContent = data.track ? data.track : d.npNoTrack;
        }
        if (stSrc && data.trackSource !== undefined) {
          stSrc.textContent = data.trackSource ? (data.trackSource + ' · LIVE') : d.npSrcDefault;
        }
      } else if (data.type === 'uiVisibility') {
        uiHidden = !!data.hidden;
        if (!uiHidden) pumpThumbCaptureQueue();
        syncAmbientState(60);
        var frame = document.getElementById('ambientPreview');
        if (uiHidden) {
          setTimeout(function () {
            if (uiHidden && frame && frame.src !== 'about:blank') {
              try { if (frame.contentWindow && frame.contentWindow.__auraDispose) frame.contentWindow.__auraDispose(); } catch (e) {}
              frame.src = 'about:blank';
              currentAmbientUrl = '';
            }
          }, 3000);
        } else if (selectedWpId && appState && appState.Library) {
          var activeWp = appState.Library.find(function (x) { return x.Id === selectedWpId; });
          if (activeWp) updateAmbientBackdrop(activeWp);
        }
      } else if (data.type === 'workshopResults') {
        renderWorkshopGrid(data.items || []);
      } else if (data.type === 'workshopProgress') {
        var b = document.querySelector('.ws-dl-btn[data-ws-id="' + data.id + '"]');
        if (b) b.textContent = getLangDict().wsDownloading + ' ' + (data.pct || 0) + '%...';
      } else if (data.type === 'workshopInstalled') {
        wsInstalledSet[data.id] = true;
        var b2 = document.querySelector('.ws-dl-btn[data-ws-id="' + data.id + '"]');
        if (b2) {
          b2.disabled = false;
          b2.classList.add('installed');
          b2.textContent = '✓ ' + getLangDict().wsInstalled;
        }
        showToast(getLangDict().toastApplied + ': ' + (data.title || ''));
      } else if (data.type === 'workshopError') {
        var b3 = document.querySelector('.ws-dl-btn[data-ws-id="' + data.id + '"]');
        if (b3) { b3.disabled = false; b3.textContent = getLangDict().wsDownloadBtn; }
        showToast('Error: ' + (data.message || ''));
      } else if (data.type === 'aiUpscaleStatus') {
        var upBtn = document.getElementById('btnAiUpscale4k');
        if (upBtn) {
          var d = getLangDict();
          var st = String(data.status || '');
          upBtn.disabled = true;
          if (st.indexOf('downloading:') === 0) upBtn.textContent = (d.aiDlEngine || 'AI') + ' ' + st.split(':')[1] + '%';
          else if (st === 'extracting') upBtn.textContent = (d.aiDlEngine || 'AI') + '...';
          else upBtn.textContent = d.aiUpscaling || '4K AI...';
        }
      } else if (data.type === 'aiUpscaleDone') {
        var upBtn2 = document.getElementById('btnAiUpscale4k');
        if (upBtn2) {
          upBtn2.disabled = false;
          upBtn2.innerHTML = '<span>' + escapeHtml(getLangDict().btnAiUpscale || '✨ AI 4K') + '</span>';
        }
        if (data.id) selectedWpId = data.id;
        showToast((getLangDict().aiDoneToast || '4K:') + ' ' + (data.title || ''));
      } else if (data.type === 'aiUpscaleError') {
        var upBtn3 = document.getElementById('btnAiUpscale4k');
        if (upBtn3) {
          upBtn3.disabled = false;
          upBtn3.innerHTML = '<span>' + escapeHtml(getLangDict().btnAiUpscale || '✨ AI 4K') + '</span>';
        }
        showToast('Error: ' + (data.message || ''));
      } else if (data.type === 'winMaxState') {
        var sh = document.getElementById('appShell');
        if (sh) {
          sh.classList.toggle('win-maximized', !!data.maximized);
          sh.classList.remove('win-morphing');
          requestAnimationFrame(function () {
            if (!sh) return;
            sh.classList.add('win-morphing');
            setTimeout(function () { if (sh) sh.classList.remove('win-morphing'); }, 260);
          });
        }
        var maxBtn = document.getElementById('btnWinMax');
        if (maxBtn) {
          maxBtn.innerHTML = data.maximized
            ? '<svg viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.4" stroke-linejoin="round"><rect x="3" y="5" width="7.5" height="7.5" rx="1.4"/><path d="M5.5 5V3.8A1.3 1.3 0 0 1 6.8 2.5h5.4a1.3 1.3 0 0 1 1.3 1.3v5.4a1.3 1.3 0 0 1-1.3 1.3H10.5"/></svg>'
            : '<svg viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linejoin="round"><rect x="3.5" y="3.5" width="9" height="9" rx="1.8"/></svg>';
        }
      }
    });
  }

  var lastMonSelectSig = '';
  var lastMonitorStripSig = '';
  var lastCatsSig = '';
  var lastGridSig = '';
  var lastInspSig = '';
  var lastEditorTplSig = '';
  var lastPlaylistsSig = '';
  var lastDesktopShellSig = '';

  function renderAll() {
    if (!appState) return;
    var s = appState.Settings;

    // HUD Telemetry
    var fpsMode = s.FpsLimit === 15 ? 'ECO · 15 FPS' : (s.FpsLimit === 30 ? 'BAL · 30 FPS' : (s.FpsLimit === 0 ? 'MAX · ∞ FPS' : 'ULTRA · ' + s.FpsLimit + ' FPS'));
    document.getElementById('hudFps').textContent = fpsMode;
    if (monitors.length > 0) {
      document.getElementById('hudRes').textContent = (monitors.length > 1 ? (monitors.length + ' MON · ') : '') + monitors[0].width + '×' + monitors[0].height;
    }
    document.getElementById('hudAudio').textContent = s.AudioReactiveEnabled ? 'WASAPI ON' : 'WASAPI OFF';

    // Topbar status (reuse shared SVG icons)
    applyPauseUiState(!!s.GlobalPause);
    applyMuteUiState(!!s.GlobalMute);

    // Monitors dropdown (dirty-checked to avoid layout churn)
    var dict = getLangDict();
    var monSel = document.getElementById('monitorSelect');
    var monSig = dict.allMonitors + '|' + monitors.map(function (m) { return m.index + ':' + m.name; }).join(',');
    if (monSel && monSig !== lastMonSelectSig) {
      lastMonSelectSig = monSig;
      var prevMon = monSel.value || '-1';
      var monFrag = document.createDocumentFragment();
      var allOpt = document.createElement('option');
      allOpt.value = '-1';
      allOpt.textContent = dict.allMonitors;
      monFrag.appendChild(allOpt);
      monitors.forEach(function (m) {
        var opt = document.createElement('option');
        opt.value = String(m.index);
        opt.textContent = m.name;
        monFrag.appendChild(opt);
      });
      monSel.innerHTML = '';
      monSel.appendChild(monFrag);
      monSel.value = prevMon;
    }
    renderMonitorStrip();

    var cntEl = document.getElementById('navLibCount');
    if (cntEl) cntEl.textContent = String((appState.Library || []).length);

    renderCategories();
    renderGrid();
    renderInspector();
    renderEditorTemplates();
    renderPlaylists();
    renderDesktopShell();
    renderSettings();
    renderClockStudio();
  }

  function renderClockStudio() {
    var c = (appState && appState.Settings && appState.Settings.Clock) || {};
    document.getElementById('clkEnabled').checked = !!c.Enabled;
    document.getElementById('clkStyle').value = c.Style || 'glass';
    document.getElementById('clkFont').value = c.Font || 'Segoe UI';
    document.getElementById('clkSize').value = c.FontSize || 84;
    document.getElementById('clkPosition').value = c.Position || 'center';
    document.getElementById('clkTextColor').value = c.TextColor || '#ffffff';
    document.getElementById('clkGlowColor').value = c.GlowColor || '#00f0ff';
    document.getElementById('clkGlow').value = c.GlowStrength !== undefined ? c.GlowStrength : 18;
    document.getElementById('clkOpacity').value = c.Opacity !== undefined ? c.Opacity : 95;
    document.getElementById('clkUse24h').checked = c.Use24h !== false;
    document.getElementById('clkShowSeconds').checked = c.ShowSeconds !== false;
    document.getElementById('clkShowDate').checked = c.ShowDate !== false;
    document.getElementById('clkGlassBg').checked = c.GlassBackdrop !== false;
    if (document.getElementById('visEnabled')) document.getElementById('visEnabled').checked = !!c.VisualizerEnabled;
    if (document.getElementById('visStyle')) document.getElementById('visStyle').value = c.VisualizerStyle || 'bars';
    if (document.getElementById('visColor')) document.getElementById('visColor').value = c.VisualizerColor || '#38bdf8';
    if (document.getElementById('visHeight')) document.getElementById('visHeight').value = c.VisualizerHeight || 110;
    if (document.getElementById('visOpacity')) document.getElementById('visOpacity').value = c.VisualizerOpacity !== undefined ? c.VisualizerOpacity : 80;
    if (document.getElementById('curEffect')) document.getElementById('curEffect').value = c.CursorEffect || 'none';
    if (document.getElementById('curColor')) document.getElementById('curColor').value = c.CursorColor || '#38bdf8';
    if (document.getElementById('sysHudEnabled')) document.getElementById('sysHudEnabled').checked = !!c.SystemHudEnabled;
    if (document.getElementById('sysHudPos')) document.getElementById('sysHudPos').value = c.SystemHudPosition || 'top-right';
    if (document.getElementById('dimStrength')) document.getElementById('dimStrength').value = c.DimmerStrength || 0;
    if (document.getElementById('dimAutoNight')) document.getElementById('dimAutoNight').checked = !!c.AutoNightDimmer;
    if (document.getElementById('dimWarmFilter')) document.getElementById('dimWarmFilter').checked = !!c.WarmNightFilter;
    if (document.getElementById('clkShowGreeting')) document.getElementById('clkShowGreeting').checked = !!c.ShowGreeting;
    if (document.getElementById('clkCustomGreeting')) document.getElementById('clkCustomGreeting').value = c.CustomGreeting || '';
    if (document.getElementById('npEnabled')) document.getElementById('npEnabled').checked = !!c.NowPlayingEnabled;
    if (document.getElementById('npPosition')) document.getElementById('npPosition').value = c.NowPlayingPosition || 'bottom-left';
    if (document.getElementById('npStyle')) document.getElementById('npStyle').value = c.NowPlayingStyle || 'glass';
    if (document.getElementById('npScale')) document.getElementById('npScale').value = c.NowPlayingScale || 100;
    if (document.getElementById('npOpacity')) document.getElementById('npOpacity').value = c.NowPlayingOpacity !== undefined ? c.NowPlayingOpacity : 92;
    if (document.getElementById('npShowEq')) document.getElementById('npShowEq').checked = c.NowPlayingShowEq !== false;
    if (document.getElementById('npShowSource')) document.getElementById('npShowSource').checked = c.NowPlayingShowSource !== false;
    if (document.getElementById('npTextColor')) document.getElementById('npTextColor').value = c.NowPlayingTextColor || '#f1f5f9';
    if (document.getElementById('npAccentColor')) document.getElementById('npAccentColor').value = c.NowPlayingAccentColor || '#38bdf8';
    if (document.getElementById('npX')) document.getElementById('npX').value = c.NowPlayingX !== undefined ? c.NowPlayingX : -1;
    if (document.getElementById('npY')) document.getElementById('npY').value = c.NowPlayingY !== undefined ? c.NowPlayingY : -1;
    if (document.getElementById('wthEnabled')) document.getElementById('wthEnabled').checked = !!c.WeatherEnabled;
    if (document.getElementById('wthCity')) document.getElementById('wthCity').value = c.WeatherCity || '';
    if (document.getElementById('wthPosition')) document.getElementById('wthPosition').value = c.WeatherPosition || 'top-left';
    if (document.getElementById('wthStyle')) document.getElementById('wthStyle').value = c.WeatherStyle || 'pill';
    if (document.getElementById('wthUnit')) document.getElementById('wthUnit').value = c.WeatherUnit || 'C';
    if (document.getElementById('wthScale')) document.getElementById('wthScale').value = c.WeatherScale || 100;
    if (document.getElementById('wthOpacity')) document.getElementById('wthOpacity').value = c.WeatherOpacity !== undefined ? c.WeatherOpacity : 92;
    if (document.getElementById('wthShowDetails')) document.getElementById('wthShowDetails').checked = c.WeatherShowDetails !== false;
    if (document.getElementById('wthTextColor')) document.getElementById('wthTextColor').value = c.WeatherTextColor || '#e0f2fe';
    if (document.getElementById('wthAccentColor')) document.getElementById('wthAccentColor').value = c.WeatherAccentColor || '#38bdf8';
    if (document.getElementById('wthX')) document.getElementById('wthX').value = c.WeatherX !== undefined ? c.WeatherX : -1;
    if (document.getElementById('wthY')) document.getElementById('wthY').value = c.WeatherY !== undefined ? c.WeatherY : -1;
    updateClockPreviewDom(readClockForm());
  }

  function renderMonitorStrip() {
    var strip = document.getElementById('monitorStrip');
    if (!strip) return;
    if (!monitors || monitors.length <= 1) {
      strip.style.display = 'none';
      lastMonitorStripSig = '';
      return;
    }
    var monSel = document.getElementById('monitorSelect');
    var curVal = (monSel && monSel.value) || '-1';
    var dict = getLangDict();
    var stripSig = curVal + '|' + curLang() + '|' + monitors.map(function (m) { return m.index + ':' + m.width + 'x' + m.height + ':' + (m.activeWpId || ''); }).join(',');
    if (stripSig === lastMonitorStripSig) return;
    lastMonitorStripSig = stripSig;

    strip.style.display = 'flex';
    var frag = document.createDocumentFragment();

    function makeCard(val, badge, title, sub, isPortrait) {
      var btn = document.createElement('button');
      btn.className = 'mon-card' + (String(curVal) === String(val) ? ' active' : '');
      btn.innerHTML =
        '<span class="mon-screen-ico' + (isPortrait ? ' portrait' : '') + '">' + escapeHtml(badge) + '</span>' +
        '<span class="mon-meta"><span class="mon-meta-top">' + escapeHtml(title) + '</span>' +
        '<span class="mon-meta-sub">' + escapeHtml(sub) + '</span></span>';
      btn.addEventListener('click', function () {
        if (monSel) monSel.value = String(val);
        renderMonitorStrip();
        renderGrid();
      });
      return btn;
    }

    frag.appendChild(makeCard('-1', monitors.length + '×', dict.allMonitors || 'All Monitors', monitors.length + ' displays', false));
    monitors.forEach(function (m) {
      var wp = (appState && appState.Library || []).find(function (x) { return x.Id === m.activeWpId; });
      var title = 'M' + (m.index + 1) + (m.primary ? ' ★' : '') + ' · ' + m.width + '×' + m.height;
      frag.appendChild(makeCard(String(m.index), 'M' + (m.index + 1), title, wp ? tPresetTitle(wp) : '—', !!m.portrait));
    });
    strip.innerHTML = '';
    strip.appendChild(frag);
  }

  function renderCategories() {
    var cats = ['Все', '★ Избранное', 'Живые', 'Обычные'];
    (appState.Library || []).forEach(function (w) {
      if (w.Category && cats.indexOf(w.Category) === -1) cats.push(w.Category);
    });
    var sig = curLang() + '|' + activeCategory + '|' + cats.join(',');
    if (sig === lastCatsSig) return;
    lastCatsSig = sig;

    var container = document.getElementById('categoryPills');
    var frag = document.createDocumentFragment();
    cats.forEach(function (c) {
      var btn = document.createElement('button');
      btn.className = 'filter-pill' + (activeCategory === c ? ' active' : '');
      btn.textContent = translateCategory(c);
      btn.addEventListener('click', function () {
        if (activeCategory === c) return;
        activeCategory = c;
        renderCategories();
        renderGrid();
      });
      frag.appendChild(btn);
    });
    container.innerHTML = '';
    container.appendChild(frag);
  }

  function patchGridStateInPlace() {
    if (!appState) return;
    var grid = document.getElementById('wallpaperGrid');
    if (!grid) return;
    var monMap = (appState.Settings && appState.Settings.MonitorWallpapers) || {};
    var activeIds = Object.values(monMap);
    var targetFps = (appState.Settings && appState.Settings.FpsLimit > 0) ? appState.Settings.FpsLimit + ' FPS' : 'MAX FPS';
    var wpById = {};
    (appState.Library || []).forEach(function (w) { wpById[w.Id] = w; });

    grid.querySelectorAll('.wp-card[data-wp-id]').forEach(function (card) {
      var id = card.getAttribute('data-wp-id');
      var w = wpById[id];
      if (!w) return;
      card.classList.toggle('selected', selectedWpId === id);

      var favBtn = card.querySelector('.wp-fav-btn');
      if (favBtn) {
        favBtn.classList.toggle('is-fav', !!w.IsFavorite);
        favBtn.textContent = w.IsFavorite ? '★' : '☆';
      }

      var fpsSpan = card.querySelector('.wp-hud-bar > span:first-child');
      if (fpsSpan && fpsSpan.textContent !== targetFps) fpsSpan.textContent = targetFps;

      var thumb = card.querySelector('.wp-thumb');
      if (thumb && !thumb.querySelector('.wp-missing-tag')) {
        var isActive = activeIds.indexOf(id) !== -1;
        var activeTag = thumb.querySelector('.wp-active-tag');
        if (isActive) {
          var activeMons = [];
          Object.keys(monMap).forEach(function (k) {
            if (monMap[k] === id) activeMons.push('M' + (parseInt(k, 10) + 1));
          });
          var activeLabel = activeMons.length > 0 && monitors.length > 1 ? activeMons.join(' · ') : 'ACTIVE';
          if (!activeTag) {
            activeTag = document.createElement('div');
            activeTag.className = 'wp-active-tag';
            thumb.appendChild(activeTag);
          }
          if (activeTag.textContent !== activeLabel) activeTag.textContent = activeLabel;
        } else if (activeTag) {
          activeTag.remove();
        }
      }
    });
  }

  function renderGrid() {
    var q = (document.getElementById('searchInput').value || '').toLowerCase();
    var grid = document.getElementById('wallpaperGrid');

    var monMap = (appState.Settings && appState.Settings.MonitorWallpapers) || {};
    var activeIds = Object.values(monMap);
    var targetFps = (appState.Settings && appState.Settings.FpsLimit > 0) ? appState.Settings.FpsLimit + ' FPS' : 'MAX FPS';

    var sortMode = (document.getElementById('sortSelect') && document.getElementById('sortSelect').value) || 'default';
    var loc = I18N_LOCALE[curLang()] || 'ru-RU';
    var cmpStr = function (a, b) { return String(a || '').localeCompare(String(b || ''), loc, { sensitivity: 'base', numeric: true }); };
    var parseSz = function (id) {
      var s = String(fileSizes[id] || '');
      var m = s.match(/([\d.,]+)\s*(MB|KB|B)/i);
      if (!m) return 0;
      var v = parseFloat(m[1].replace(',', '.')) || 0;
      var u = m[2].toUpperCase();
      return u === 'MB' ? v * 1024 * 1024 : (u === 'KB' ? v * 1024 : v);
    };

    var items = (appState.Library || []).map(function (w, idx) { return { w: w, idx: idx }; });
    if (sortMode === 'custom') {
      items.sort(function (a, b) {
        var ac = a.w.IsBuiltIn ? 1 : 0;
        var bc = b.w.IsBuiltIn ? 1 : 0;
        if (ac !== bc) return ac - bc;
        return (!a.w.IsBuiltIn && !b.w.IsBuiltIn) ? (b.idx - a.idx) : (a.idx - b.idx);
      });
    } else if (sortMode === 'fav') {
      items.sort(function (a, b) {
        var df = (b.w.IsFavorite ? 1 : 0) - (a.w.IsFavorite ? 1 : 0);
        if (df !== 0) return df;
        var da = (activeIds.indexOf(b.w.Id) !== -1 ? 1 : 0) - (activeIds.indexOf(a.w.Id) !== -1 ? 1 : 0);
        if (da !== 0) return da;
        return cmpStr(tPresetTitle(a.w), tPresetTitle(b.w));
      });
    } else if (sortMode === 'name') {
      items.sort(function (a, b) { return cmpStr(tPresetTitle(a.w), tPresetTitle(b.w)); });
    } else if (sortMode === 'nameDesc') {
      items.sort(function (a, b) { return cmpStr(tPresetTitle(b.w), tPresetTitle(a.w)); });
    } else if (sortMode === 'type') {
      items.sort(function (a, b) {
        var dc = cmpStr(translateCategory(a.w.Category || a.w.Type), translateCategory(b.w.Category || b.w.Type));
        if (dc !== 0) return dc;
        return cmpStr(tPresetTitle(a.w), tPresetTitle(b.w));
      });
    } else if (sortMode === 'size') {
      items.sort(function (a, b) {
        var ds = parseSz(b.w.Id) - parseSz(a.w.Id);
        if (ds !== 0) return ds;
        return cmpStr(tPresetTitle(a.w), tPresetTitle(b.w));
      });
    }

    var filtered = [];
    for (var i = 0; i < items.length; i++) {
      var w = items[i].w;
      if (activeCategory === '★ Избранное' && !w.IsFavorite) continue;
      if (activeCategory === 'Живые' && w.Type === 'image') continue;
      if (activeCategory === 'Обычные' && w.Type !== 'image') continue;
      if (activeCategory !== 'Все' && activeCategory !== '★ Избранное' && activeCategory !== 'Живые' && activeCategory !== 'Обычные' && w.Category !== activeCategory) continue;
      var dispTitle = tPresetTitle(w);
      if (q && (w.Title || '').toLowerCase().indexOf(q) === -1 && dispTitle.toLowerCase().indexOf(q) === -1) continue;
      filtered.push({ w: w, dispTitle: dispTitle });
    }

    var sig = curLang() + '|' + sortMode + '|' + activeCategory + '|' + q + '|' + filtered.map(function (it) {
      return it.w.Id + ':' + it.dispTitle + ':' + (fileSizes[it.w.Id] || '') + ':' + (previewUrls[it.w.Id] ? 1 : 0);
    }).join(',');

    if (sig === lastGridSig && grid.children.length > 0) {
      patchGridStateInPlace();
      return;
    }
    lastGridSig = sig;

    var gridFrag = document.createDocumentFragment();
    var renderedCount = 0;
    filtered.forEach(function (entry) {
      var w = entry.w;
      var dispTitle = entry.dispTitle;
      var isActive = activeIds.indexOf(w.Id) !== -1;
      var activeMons = [];
      Object.keys(monMap).forEach(function (k) {
        if (monMap[k] === w.Id) activeMons.push('M' + (parseInt(k, 10) + 1));
      });
      var activeLabel = activeMons.length > 0 && monitors.length > 1 ? activeMons.join(' · ') : 'ACTIVE';
      var card = document.createElement('div');
      card.className = 'wp-card' + (selectedWpId === w.Id ? ' selected' : '');
      card.setAttribute('data-wp-id', w.Id);
      renderedCount++;

      card.setAttribute('data-wp-id', w.Id);

      var icon = w.Type === 'video' ? '🎬' : w.Type === 'audio' ? '🎵' : w.Type === 'shader' ? '🌌' : w.Type === 'image' ? '🖼' : '✦';
      var sz = fileSizes[w.Id] || '—';
      var isMissing = (!w.IsBuiltIn && w.Type !== 'url' && sz === '—');
      var mediaUrl = previewUrls[w.Id] || '';
      var thumbUrl = thumbUrls[w.Id] || (w.Type === 'image' ? mediaUrl : '');

      var fallbackHtml = '<span class="wp-fallback-vis" style="opacity:0.75;">' + icon + '</span>';
      if (w.Id === 'preset_neon_audio') {
        fallbackHtml = '<div class="mini-vis wp-fallback-vis"><div class="mini-bars"><span></span><span></span><span></span><span></span><span></span></div></div>';
      } else if (w.Id === 'preset_blackhole' || w.Id === 'preset_warp' || w.Id === 'preset_isometric' || w.Id === 'preset_eclipse' || w.Id === 'preset_cyber_horizon' || w.Id === 'preset_dna_helix' || w.Id === 'preset_neural' || w.Id === 'preset_orbital' || w.Id === 'preset_wormhole' || w.Id === 'preset_aura_x') {
        fallbackHtml = '<div class="mini-vis wp-fallback-vis"><div class="mini-ring"></div></div>';
      } else if (w.Id === 'preset_synthwave') {
        fallbackHtml = '<div class="mini-vis wp-fallback-vis"><div class="mini-sun"></div></div>';
      } else if (w.Id === 'preset_plasma' || w.Id === 'preset_ink' || w.Id === 'preset_mercury' || w.Id === 'preset_deep_nebula' || w.Id === 'preset_quantum_waves' || w.Id === 'preset_crystal' || w.Id === 'preset_biolum') {
        fallbackHtml = '<div class="mini-vis wp-fallback-vis"><div class="mini-plasma"></div></div>';
      } else if (w.Id === 'preset_aurora' || w.Id === 'preset_ocean' || w.Id === 'preset_topography' || w.Id === 'preset_cyber_rain' || w.Id === 'preset_cyber_city' || w.Id === 'preset_snowfall') {
        fallbackHtml = '<div class="mini-vis wp-fallback-vis"><div class="mini-aurora"></div></div>';
      } else if (w.Id === 'preset_glass_hud') {
        var now = new Date();
        var hh = (now.getHours() < 10 ? '0' : '') + now.getHours();
        var mm = (now.getMinutes() < 10 ? '0' : '') + now.getMinutes();
        fallbackHtml = '<div class="mini-vis wp-fallback-vis"><div class="mini-clock">' + hh + ':' + mm + '</div></div>';
      }

      var visualHtml = fallbackHtml;
      if (w.Type === 'video' && mediaUrl) {
        visualHtml =
          fallbackHtml +
          '<img class="wp-media-thumb wp-poster' + (thumbUrl ? ' is-loaded' : '') + '"' + (thumbUrl ? (' src="' + thumbUrl + '"') : '') + ' decoding="async" />' +
          '<video class="wp-media-thumb wp-hover-vid" data-src="' + mediaUrl + '" muted playsinline preload="none" loop></video>';
      } else if (w.Type === 'image' && mediaUrl) {
        visualHtml = '<img class="wp-media-thumb wp-poster is-loaded" src="' + mediaUrl + '" loading="lazy" decoding="async" />';
      } else if (mediaUrl) {
        visualHtml =
          fallbackHtml +
          '<img class="wp-media-thumb wp-poster' + (thumbUrl ? ' is-loaded' : '') + '"' + (thumbUrl ? (' src="' + thumbUrl + '"') : '') + ' decoding="async" />';
      }

      var hasReadyThumb = !!thumbUrl;
      card.innerHTML =
        '<div class="wp-thumb' + (hasReadyThumb ? ' has-thumb' : '') + '">' +
          visualHtml +
          '<div class="wp-badge">' + escapeHtml(translateCategory(w.Category || w.Type)) + '</div>' +
          (isMissing ? '<div class="wp-missing-tag">MISSING</div>' : (isActive ? '<div class="wp-active-tag">' + activeLabel + '</div>' : '')) +
          '<div class="wp-hud-bar"><span>' + targetFps + '</span><span style="margin-right:32px;">' + escapeHtml(sz) + '</span></div>' +
          '<button class="wp-fav-btn' + (w.IsFavorite ? ' is-fav' : '') + '" title="Избранное">' + (w.IsFavorite ? '★' : '☆') + '</button>' +
        '</div>' +
        '<div class="wp-info">' +
          '<div class="wp-title">' + escapeHtml(dispTitle) + '</div>' +
          '<div class="wp-meta"><span>' + escapeHtml(w.Author || '') + '</span>' +
          (w.IsAudioReactive ? '<span class="wp-audio-pill">AUDIO</span>' : '') + '</div>' +
        '</div>';

      var favBtn = card.querySelector('.wp-fav-btn');
      if (favBtn) {
        favBtn.addEventListener('click', function (ev) {
          ev.stopPropagation();
          w.IsFavorite = !w.IsFavorite;
          favBtn.classList.toggle('is-fav', !!w.IsFavorite);
          favBtn.textContent = w.IsFavorite ? '★' : '☆';
          send('toggleFavorite', { id: w.Id });
        });
      }
      var thumbVid = card.querySelector('video.wp-hover-vid');
      if (thumbVid) {
        card.addEventListener('mouseenter', function () {
          var ds = thumbVid.getAttribute('data-src');
          if (ds && !thumbVid.getAttribute('src')) thumbVid.src = ds;
          thumbVid.play().then(function () {
            thumbVid.classList.add('is-playing');
          }).catch(function () {});
        });
        card.addEventListener('mouseleave', function () {
          thumbVid.classList.remove('is-playing');
          thumbVid.pause();
          thumbVid.removeAttribute('src');
          thumbVid.load();
        });
      }

      if (!thumbUrl && mediaUrl && !thumbCapturedSet[w.Id]) {
        if (w.Type === 'video') {
          enqueueThumbCapture(w.Id, 'video', mediaUrl);
        } else if (w.Type !== 'image' && w.Type !== 'url') {
          enqueueThumbCapture(w.Id, 'scene', mediaUrl);
        }
      }

      card.addEventListener('click', function () {
        if (selectedWpId === w.Id) return;
        selectedWpId = w.Id;
        grid.querySelectorAll('.wp-card.selected').forEach(function (el) { el.classList.remove('selected'); });
        card.classList.add('selected');
        renderInspector(true);
      });
      card.addEventListener('contextmenu', function (ev) {
        ev.preventDefault();
        ctxTargetWp = w;
        selectedWpId = w.Id;
        grid.querySelectorAll('.wp-card.selected').forEach(function (el) { el.classList.remove('selected'); });
        card.classList.add('selected');
        renderInspector(true);
        var isLocal = !w.IsBuiltIn && w.Type !== 'url';
        document.getElementById('ctxReveal').style.display = isLocal ? 'block' : 'none';
        document.getElementById('ctxDelete').style.display = w.IsBuiltIn ? 'none' : 'block';
        document.getElementById('ctxDelSep').style.display = w.IsBuiltIn ? 'none' : 'block';
        ctxMenu.style.display = 'flex';
        var mx = Math.min(ev.clientX, window.innerWidth - 220);
        var my = Math.min(ev.clientY, window.innerHeight - 230);
        ctxMenu.style.left = mx + 'px';
        ctxMenu.style.top = my + 'px';
      });
      card.addEventListener('dblclick', function () {
        selectedWpId = w.Id;
        var monIdx = parseInt(document.getElementById('monitorSelect').value, 10);
        var resolvedMon = isNaN(monIdx) ? -1 : monIdx;
        applyWallpaperOptimistic(w.Id, resolvedMon);
        send('applyWallpaper', { wallpaperId: w.Id, monitorIndex: resolvedMon });
        showToast('Применено: ' + w.Title);
      });

      gridFrag.appendChild(card);
    });

    if (renderedCount === 0) {
      var dict = getLangDict();
      var emptyBox = document.createElement('div');
      emptyBox.className = 'lib-empty-state';
      emptyBox.innerHTML =
        '<div class="lib-empty-ico">✦</div>' +
        '<div class="lib-empty-msg">' + escapeHtml(dict.libEmpty || 'No wallpapers match your filter') + '</div>' +
        '<button type="button" class="btn btn-ghost lib-reset-btn">' + escapeHtml(dict.libResetFilter || 'Reset filters') + '</button>';
      var resetBtn = emptyBox.querySelector('.lib-reset-btn');
      if (resetBtn) {
        resetBtn.addEventListener('click', function () {
          var si = document.getElementById('searchInput');
          if (si) si.value = '';
          activeCategory = 'Все';
          renderCategories();
          renderGrid();
        });
      }
      gridFrag.appendChild(emptyBox);
    }

    grid.innerHTML = '';
    grid.appendChild(gridFrag);
    pumpThumbCaptureQueue();
  }

  function applyCardThumbInPlace(wpId, srcUrl) {
    if (!wpId || !srcUrl) return;
    var grid = document.getElementById('wallpaperGrid');
    if (!grid) return;
    var card = grid.querySelector('.wp-card[data-wp-id="' + wpId.replace(/"/g, '\\"') + '"]');
    if (!card) return;
    var thumbEl = card.querySelector('.wp-thumb');
    var img = card.querySelector('img.wp-poster');
    if (!img && thumbEl) {
      img = document.createElement('img');
      img.className = 'wp-media-thumb wp-poster';
      img.decoding = 'async';
      thumbEl.insertBefore(img, thumbEl.firstChild);
    }
    if (img) {
      img.onload = function () {
        img.classList.add('is-loaded');
        if (thumbEl) thumbEl.classList.add('has-thumb');
      };
      img.src = srcUrl;
      if (img.complete && img.naturalWidth > 0) {
        img.classList.add('is-loaded');
        if (thumbEl) thumbEl.classList.add('has-thumb');
      }
    }
  }

  function enqueueThumbCapture(id, kind, url) {
    if (!id || !url || thumbUrls[id] || thumbCapturedSet[id]) return;
    for (var i = 0; i < thumbQueue.length; i++) {
      if (thumbQueue[i].id === id) return;
    }
    thumbQueue.push({ id: id, kind: kind, url: url });
  }

  function prioritizeVisibleThumbQueue() {
    if (thumbQueue.length <= 1) return;
    var grid = document.getElementById('wallpaperGrid');
    if (!grid) return;
    var vh = window.innerHeight || 900;
    thumbQueue.sort(function (a, b) {
      var ca = grid.querySelector('.wp-card[data-wp-id="' + a.id.replace(/"/g, '\\"') + '"]');
      var cb = grid.querySelector('.wp-card[data-wp-id="' + b.id.replace(/"/g, '\\"') + '"]');
      var ra = ca ? ca.getBoundingClientRect() : null;
      var rb = cb ? cb.getBoundingClientRect() : null;
      var va = ra && ra.bottom > 0 && ra.top < vh ? 0 : 1;
      var vb = rb && rb.bottom > 0 && rb.top < vh ? 0 : 1;
      if (va !== vb) return va - vb;
      // Prioritize videos before shader scenes so local downloaded videos appear first
      if (a.kind !== b.kind) return a.kind === 'video' ? -1 : 1;
      return 0;
    });
  }

  function cleanupThumbCapturersIfIdle() {
    if (thumbQueueActive || thumbQueue.length > 0) return;
    if (thumbCaptureFrame) {
      try {
        if (thumbCaptureFrame.contentWindow && thumbCaptureFrame.contentWindow.__auraDispose)
          thumbCaptureFrame.contentWindow.__auraDispose();
      } catch (e) {}
      try { thumbCaptureFrame.remove(); } catch (e) {}
      thumbCaptureFrame = null;
    }
    if (thumbCaptureVideo) {
      try { thumbCaptureVideo.pause(); thumbCaptureVideo.removeAttribute('src'); thumbCaptureVideo.load(); } catch (e) {}
      try { thumbCaptureVideo.remove(); } catch (e) {}
      thumbCaptureVideo = null;
    }
  }

  function pumpThumbCaptureQueue() {
    if (thumbQueueActive || uiHidden) return;
    if (thumbQueue.length === 0) {
      cleanupThumbCapturersIfIdle();
      return;
    }
    prioritizeVisibleThumbQueue();
    var job = thumbQueue.shift();
    if (!job || thumbUrls[job.id] || thumbCapturedSet[job.id]) {
      setTimeout(pumpThumbCaptureQueue, 16);
      return;
    }
    thumbQueueActive = true;
    if (job.kind === 'video') {
      captureVideoThumbJob(job, function () {
        thumbQueueActive = false;
        setTimeout(pumpThumbCaptureQueue, 40);
      });
    } else {
      captureSceneThumbJob(job, function () {
        thumbQueueActive = false;
        setTimeout(pumpThumbCaptureQueue, 60);
      });
    }
  }

  function captureVideoThumbJob(job, done) {
    var finished = false;
    function finish(dataUrl) {
      if (finished) return;
      finished = true;
      thumbCapturedSet[job.id] = true;
      if (thumbCaptureVideo) {
        try { thumbCaptureVideo.pause(); thumbCaptureVideo.removeAttribute('src'); thumbCaptureVideo.load(); } catch (e) {}
      }
      if (dataUrl && dataUrl.length > 1400) {
        thumbUrls[job.id] = dataUrl;
        applyCardThumbInPlace(job.id, dataUrl);
        send('saveThumbCache', { id: job.id, dataUrl: dataUrl });
      }
      done();
    }

    if (!thumbCaptureVideo) {
      thumbCaptureVideo = document.createElement('video');
      thumbCaptureVideo.muted = true;
      thumbCaptureVideo.playsInline = true;
      thumbCaptureVideo.preload = 'auto';
      thumbCaptureVideo.style.cssText = 'position:fixed;left:0;top:0;width:480px;height:270px;opacity:0.001;pointer-events:none;z-index:-1;';
      document.body.appendChild(thumbCaptureVideo);
    }

    var v = thumbCaptureVideo;
    var timer = setTimeout(function () { finish(''); }, 3200);
    var grabbed = false;

    function grabFrame() {
      if (grabbed || finished) return;
      if (!v.videoWidth || !v.videoHeight) return;
      grabbed = true;
      clearTimeout(timer);
      try {
        var tw = 480, th = 270;
        var cv = document.createElement('canvas');
        cv.width = tw; cv.height = th;
        var ctx = cv.getContext('2d');
        ctx.fillStyle = '#060812';
        ctx.fillRect(0, 0, tw, th);
        var scale = Math.max(tw / v.videoWidth, th / v.videoHeight);
        var dw = v.videoWidth * scale, dh = v.videoHeight * scale;
        ctx.drawImage(v, (tw - dw) * 0.5, (th - dh) * 0.5, dw, dh);
        finish(cv.toDataURL('image/jpeg', 0.85));
      } catch (e) {
        finish('');
      }
    }

    v.onloadedmetadata = function () {
      try {
        var dur = (isFinite(v.duration) && v.duration > 0) ? v.duration : 0;
        var seekTo = dur > 2.0 ? Math.min(1.2, dur * 0.18) : (dur > 0.3 ? dur * 0.3 : 0.05);
        v.currentTime = seekTo;
      } catch (e) {
        setTimeout(grabFrame, 120);
      }
    };
    v.onseeked = function () { setTimeout(grabFrame, 40); };
    v.onloadeddata = function () {
      if (v.currentTime === 0) setTimeout(grabFrame, 280);
    };
    v.onerror = function () { clearTimeout(timer); finish(''); };
    v.src = job.url;
    try { v.load(); } catch (e) {}
  }

  function captureSceneThumbJob(job, done) {
    var finished = false;
    function finish(dataUrl) {
      if (finished) return;
      finished = true;
      thumbCapturedSet[job.id] = true;
      if (thumbCaptureFrame) {
        try {
          if (thumbCaptureFrame.contentWindow && thumbCaptureFrame.contentWindow.__auraDispose)
            thumbCaptureFrame.contentWindow.__auraDispose();
        } catch (e) {}
        try { thumbCaptureFrame.src = 'about:blank'; } catch (e) {}
      }
      if (dataUrl && dataUrl.length > 1400) {
        thumbUrls[job.id] = dataUrl;
        applyCardThumbInPlace(job.id, dataUrl);
        send('saveThumbCache', { id: job.id, dataUrl: dataUrl });
      }
      done();
    }

    if (!thumbCaptureFrame) {
      thumbCaptureFrame = document.createElement('iframe');
      thumbCaptureFrame.setAttribute('aria-hidden', 'true');
      thumbCaptureFrame.style.cssText = 'position:fixed;left:0;top:0;width:480px;height:270px;border:none;opacity:0.001;pointer-events:none;z-index:-1;';
      document.body.appendChild(thumbCaptureFrame);
    }

    var fr = thumbCaptureFrame;
    var timer = setTimeout(function () { finish(''); }, 2600);
    fr.onload = function () {
      if (finished) return;
      setTimeout(function () {
        if (finished) return;
        clearTimeout(timer);
        var dataUrl = '';
        try {
          var cw = fr.contentWindow;
          if (cw && typeof cw.__auraCaptureThumb === 'function') {
            dataUrl = cw.__auraCaptureThumb(480, 270) || '';
          }
        } catch (e) {}
        finish(dataUrl);
      }, 560);
    };
    fr.onerror = function () { clearTimeout(timer); finish(''); };
    fr.src = job.url + '#thumb';
  }

  var pendingParamWpId = null;
  var pendingParamPatch = {};
  var flushInspectorParams = createBridgeThrottler(function () {
    if (!pendingParamWpId) return;
    var wpId = pendingParamWpId;
    var patch = pendingParamPatch;
    pendingParamPatch = {};
    if (Object.keys(patch).length === 0) return;
    send('updateParams', { wallpaperId: wpId, params: patch });
    try {
      var frame = document.getElementById('ambientPreview');
      if (frame && frame.contentWindow && frame.contentWindow.__auraUpdateParams) {
        frame.contentWindow.__auraUpdateParams(patch);
      }
    } catch (e) {}
  }, 32);

  function queueInspectorParam(wpId, patch, immediate) {
    if (pendingParamWpId && pendingParamWpId !== wpId) {
      flushInspectorParams.flush();
    }
    pendingParamWpId = wpId;
    Object.assign(pendingParamPatch, patch);
    flushInspectorParams();
    if (immediate) flushInspectorParams.flush();
  }

  function renderInspector(force) {
    var empty = document.getElementById('inspectorEmpty');
    var body = document.getElementById('inspectorBody');
    var wp = (appState.Library || []).find(function (x) { return x.Id === selectedWpId; });
    if (!wp) {
      empty.style.display = 'block';
      body.style.display = 'none';
      lastInspSig = '';
      return;
    }

    updateAmbientBackdrop(wp);

    empty.style.display = 'none';
    body.style.display = 'block';

    var resText = monitors.length > 0 ? (monitors[0].width + '×' + monitors[0].height) : 'AUTO';
    var fpsText = (appState.Settings && appState.Settings.FpsLimit > 0) ? appState.Settings.FpsLimit + ' FPS' : 'UNLIMITED';
    var dispTitle = tPresetTitle(wp);
    var focusModeVal = (wp.Params && wp.Params.focusMode) || '';

    document.getElementById('inspType').textContent = translateCategory(wp.Category || wp.Type || '').toUpperCase();
    document.getElementById('inspSize').textContent = fileSizes[wp.Id] || '—';
    document.getElementById('inspTitle').textContent = dispTitle;
    document.getElementById('inspDesc').textContent = tPresetDesc(wp);
    document.getElementById('btnDeleteSelected').style.display = wp.IsBuiltIn ? 'none' : 'block';
    document.getElementById('btnRevealFile').style.display = (!wp.IsBuiltIn && wp.Type !== 'url') ? 'inline-block' : 'none';
    var aiBox = document.getElementById('aiUpscaleBox');
    if (aiBox) aiBox.style.display = (wp.Type === 'image') ? 'block' : 'none';
    var brushBox = document.getElementById('focusBrushBox');
    if (brushBox) brushBox.style.display = ((wp.Type === 'video' || wp.Type === 'image') && focusModeVal === 'Своя кисть (Маска)') ? 'block' : 'none';

    document.getElementById('inspSpecs').innerHTML =
      '<span class="spec-tag">' + resText + '</span>' +
      '<span class="spec-tag">' + fpsText + '</span>' +
      '<span class="spec-tag">' + (wp.Type || '').toUpperCase() + '</span>' +
      (wp.IsAudioReactive ? '<span class="spec-tag" style="color:var(--neon-cyan);">WASAPI SYNC</span>' : '');

    var inspSig = wp.Id + '|' + curLang() + '|' + (wp.ParamSchema ? wp.ParamSchema.length : 0) + '|' + JSON.stringify(wp.Params || {});
    if (!force && inspSig === lastInspSig) return;
    lastInspSig = inspSig;

    var gradesEl = document.getElementById('inspGrades');
    if (gradesEl) {
      if (wp.Type === 'video' || wp.Type === 'image') {
        gradesEl.style.display = 'flex';
        var gradesFrag = document.createDocumentFragment();
        var grades = [
          { name: 'Обычный', p: { brightness: 100, contrast: 100, saturation: 100, hue: 0, vignette: 0 } },
          { name: 'Кино', p: { brightness: 95, contrast: 118, saturation: 88, hue: 195, vignette: 35 } },
          { name: 'Нуар Ч/Б', p: { brightness: 96, contrast: 132, saturation: 0, hue: 0, vignette: 45 } },
          { name: 'HDR', p: { brightness: 105, contrast: 120, saturation: 135, hue: 0, vignette: 15 } },
          { name: 'Закат', p: { brightness: 102, contrast: 110, saturation: 125, hue: 345, vignette: 25 } }
        ];
        grades.forEach(function (g) {
          var b = document.createElement('button');
          b.className = 'grade-pill';
          b.textContent = tParam(g.name);
          b.addEventListener('click', function () {
            wp.Params = Object.assign({}, wp.Params, g.p);
            queueInspectorParam(wp.Id, g.p, true);
            renderInspector(true);
            showToast(tParam(g.name));
          });
          gradesFrag.appendChild(b);
        });
        if (wp.Type === 'video') {
          [0.5, 1.0, 1.5, 2.0].forEach(function (sp) {
            var sb = document.createElement('button');
            sb.className = 'grade-pill';
            sb.textContent = sp + 'x';
            sb.addEventListener('click', function () {
              wp.Params = Object.assign({}, wp.Params, { speed: sp });
              queueInspectorParam(wp.Id, { speed: sp }, true);
              renderInspector(true);
              showToast('Скорость видео: ' + sp + 'x');
            });
            gradesFrag.appendChild(sb);
          });
        }
        gradesEl.innerHTML = '';
        gradesEl.appendChild(gradesFrag);
      } else {
        gradesEl.style.display = 'none';
      }
    }

    var paramsEl = document.getElementById('inspParams');
    var schema = wp.ParamSchema || [];
    if (schema.length === 0) {
      paramsEl.innerHTML = '<div style="font-size:12px;color:var(--text-muted);">' + escapeHtml(getLangDict().inspNoParams) + '</div>';
      return;
    }

    var paramsFrag = document.createDocumentFragment();
    var useGroups = schema.length > 7;
    var groupContainers = {};
    if (useGroups) {
      var lCode = (appState && appState.Settings && appState.Settings.Language) || 'ru';
      var gNames = lCode === 'uk'
        ? { qual: 'Якість і відтворення', focus: 'Фокус і блюр', fx: 'Ефекти та аудіо', color: 'Колір і кадр' }
        : (lCode === 'en'
          ? { qual: 'Quality & Playback', focus: 'Focus & Blur', fx: 'Effects & Audio', color: 'Color & Framing' }
          : { qual: 'Качество и воспроизведение', focus: 'Фокус и блюр', fx: 'Эффекты и аудио', color: 'Цвет и кадр' });
      ['qual', 'focus', 'fx', 'color'].forEach(function (gk, idx) {
        var det = document.createElement('details');
        det.className = 'insp-group';
        if (idx === 0) det.open = true;
        var sum = document.createElement('summary');
        sum.className = 'insp-group-title';
        sum.textContent = gNames[gk];
        var gBody = document.createElement('div');
        gBody.className = 'insp-group-body';
        det.appendChild(sum);
        det.appendChild(gBody);
        paramsFrag.appendChild(det);
        groupContainers[gk] = { det: det, body: gBody, count: 0 };
      });
    }

    function pickParamGroup(key) {
      if (key === 'upscale' || key === 'upscaleStrength' || key === 'speed' || key === 'volume' || key === 'fit' || key === 'zoom' || key === 'showClock') return 'qual';
      if (key.indexOf('focus') === 0 || key === 'blur') return 'focus';
      if (key === 'particleEffect' || key.indexOf('parallax') === 0 || key.indexOf('audio') === 0 || key === 'scanlines' || key === 'vignette') return 'fx';
      return 'color';
    }

    schema.forEach(function (def) {
      var val = (wp.Params && wp.Params[def.Key] !== undefined) ? wp.Params[def.Key] : def.DefaultValue;
      var wrap = document.createElement('div');
      wrap.className = 'param-item';

      var lblText = tParam(def.Label);
      if (def.Type === 'range') {
        wrap.innerHTML = '<div class="param-label"><span>' + escapeHtml(lblText) + '</span><span class="param-val" id="pv_' + def.Key + '">' + val + '</span></div>';
        var valSpan = wrap.querySelector('.param-val');
        var inp = document.createElement('input');
        inp.type = 'range'; inp.min = def.Min; inp.max = def.Max; inp.step = def.Step; inp.value = val;
        inp.addEventListener('input', function () {
          var num = parseFloat(inp.value);
          if (valSpan) valSpan.textContent = num;
          wp.Params[def.Key] = num;
          var patch = {}; patch[def.Key] = num;
          queueInspectorParam(wp.Id, patch, false);
        });
        inp.addEventListener('change', function () {
          flushInspectorParams.flush();
        });
        wrap.appendChild(inp);
      } else if (def.Type === 'color') {
        wrap.innerHTML = '<div class="param-label"><span>' + escapeHtml(lblText) + '</span><span class="param-val">' + (val || '') + '</span></div>';
        var colSpan = wrap.querySelector('.param-val');
        var col = document.createElement('input');
        col.type = 'color'; col.value = val || '#00f0ff';
        col.addEventListener('input', function () {
          if (colSpan) colSpan.textContent = col.value;
          wp.Params[def.Key] = col.value;
          var patch = {}; patch[def.Key] = col.value;
          queueInspectorParam(wp.Id, patch, false);
        });
        col.addEventListener('change', function () {
          flushInspectorParams.flush();
        });
        wrap.appendChild(col);
      } else if (def.Type === 'toggle') {
        var lbl = document.createElement('label');
        lbl.className = 'toggle-label';
        var cb = document.createElement('input');
        cb.type = 'checkbox'; cb.checked = !!val;
        cb.addEventListener('change', function () {
          wp.Params[def.Key] = cb.checked;
          var patch = {}; patch[def.Key] = cb.checked;
          queueInspectorParam(wp.Id, patch, true);
        });
        lbl.appendChild(cb);
        var sp = document.createElement('span'); sp.textContent = lblText;
        lbl.appendChild(sp);
        wrap.appendChild(lbl);
      } else if (def.Type === 'select') {
        wrap.innerHTML = '<div class="param-label"><span>' + escapeHtml(lblText) + '</span></div>';
        var sel = document.createElement('select');
        sel.className = 'select-pill';
        (def.Options || []).forEach(function (o) {
          var opt = document.createElement('option');
          opt.value = o; opt.textContent = tParam(o);
          sel.appendChild(opt);
        });
        sel.value = val;
        sel.addEventListener('change', function () {
          wp.Params[def.Key] = sel.value;
          var patch = {}; patch[def.Key] = sel.value;
          queueInspectorParam(wp.Id, patch, true);
          if (def.Key === 'focusMode') {
            var bBox = document.getElementById('focusBrushBox');
            if (bBox) bBox.style.display = (sel.value === 'Своя кисть (Маска)') ? 'block' : 'none';
          }
        });
        wrap.appendChild(sel);
      }

      if (useGroups) {
        var gk = pickParamGroup(def.Key);
        groupContainers[gk].body.appendChild(wrap);
        groupContainers[gk].count++;
      } else {
        paramsFrag.appendChild(wrap);
      }
    });
    if (useGroups) {
      Object.keys(groupContainers).forEach(function (gk) {
        if (groupContainers[gk].count === 0) groupContainers[gk].det.style.display = 'none';
      });
    }
    paramsEl.innerHTML = '';
    paramsEl.appendChild(paramsFrag);
    syncRangesIn(paramsEl);
  }

  function renderEditorTemplates() {
    var sel = document.getElementById('sceneTemplateSelect');
    if (!sel) return;
    var lib = appState.Library || [];
    var sig = curLang() + '|' + lib.filter(function (w) {
      return w.Type === 'shader' || w.Type === 'audio' || w.Type === 'web' || w.Type === 'scene';
    }).map(function (w) { return w.Id + ':' + tPresetTitle(w); }).join(',');
    if (sig === lastEditorTplSig) return;
    lastEditorTplSig = sig;

    var cur = sel.value;
    var frag = document.createDocumentFragment();
    var first = document.createElement('option');
    first.value = '';
    first.textContent = getLangDict().edNewTpl || 'New Template (Canvas + Audio)';
    frag.appendChild(first);
    lib.forEach(function (w) {
      if (w.Type === 'shader' || w.Type === 'audio' || w.Type === 'web' || w.Type === 'scene') {
        var opt = document.createElement('option');
        opt.value = w.Id;
        opt.textContent = tParam('Редактировать: ') + tPresetTitle(w);
        frag.appendChild(opt);
      }
    });
    sel.innerHTML = '';
    sel.appendChild(frag);
    sel.value = cur;
  }

  function renderPlaylists() {
    var pl = (appState.Playlists && appState.Playlists[0]) || { Name: 'Слайд-шоу', IntervalSeconds: 180, Shuffle: false, WallpaperIds: [] };
    var dn = (appState.Settings && appState.Settings.DayNight) || {};
    var rules = (appState.Settings && appState.Settings.AppRules) || [];
    var lib = appState.Library || [];
    var sig = curLang() + '|' + (appState.Settings.PlaylistEnabled ? 1 : 0) + '|' + JSON.stringify(pl) + '|' + JSON.stringify(dn) + '|' + JSON.stringify(rules) + '|' + lib.map(function (w) { return w.Id + ':' + tPresetTitle(w); }).join(',');
    if (sig === lastPlaylistsSig) return;
    lastPlaylistsSig = sig;

    document.getElementById('plEnabled').checked = !!appState.Settings.PlaylistEnabled;
    document.getElementById('plName').value = pl.Name || '';
    document.getElementById('plInterval').value = String(pl.IntervalSeconds || 180);
    document.getElementById('plShuffle').checked = !!pl.Shuffle;

    var list = document.getElementById('plWallpapersList');
    var listFrag = document.createDocumentFragment();
    lib.forEach(function (w) {
      var lbl = document.createElement('label');
      lbl.className = 'pl-item';
      var cb = document.createElement('input');
      cb.type = 'checkbox'; cb.className = 'pl-wp-check'; cb.value = w.Id;
      cb.checked = (pl.WallpaperIds || []).indexOf(w.Id) !== -1;
      lbl.appendChild(cb);
      var sp = document.createElement('span'); sp.textContent = tPresetTitle(w);
      lbl.appendChild(sp);
      listFrag.appendChild(lbl);
    });
    list.innerHTML = '';
    list.appendChild(listFrag);

    // Day / Night selectors
    document.getElementById('dnEnabled').checked = !!dn.Enabled;
    document.getElementById('dnDayHour').value = dn.DayStartHour !== undefined ? dn.DayStartHour : 7;
    document.getElementById('dnNightHour').value = dn.NightStartHour !== undefined ? dn.NightStartHour : 20;
    var daySel = document.getElementById('dnDayWp');
    var nightSel = document.getElementById('dnNightWp');
    var dayFrag = document.createDocumentFragment();
    var nightFrag = document.createDocumentFragment();
    lib.forEach(function (w) {
      var title = tPresetTitle(w);
      var o1 = document.createElement('option'); o1.value = w.Id; o1.textContent = title; dayFrag.appendChild(o1);
      var o2 = document.createElement('option'); o2.value = w.Id; o2.textContent = title; nightFrag.appendChild(o2);
    });
    daySel.innerHTML = ''; daySel.appendChild(dayFrag);
    nightSel.innerHTML = ''; nightSel.appendChild(nightFrag);
    if (dn.DayWallpaperId) daySel.value = dn.DayWallpaperId;
    if (dn.NightWallpaperId) nightSel.value = dn.NightWallpaperId;

    // Per-App Rules
    var ruleSel = document.getElementById('ruleWpSelect');
    if (ruleSel) {
      var ruleOptFrag = document.createDocumentFragment();
      lib.forEach(function (w) {
        var o = document.createElement('option'); o.value = w.Id; o.textContent = tPresetTitle(w); ruleOptFrag.appendChild(o);
      });
      ruleSel.innerHTML = '';
      ruleSel.appendChild(ruleOptFrag);
    }
    var rulesList = document.getElementById('appRulesList');
    if (rulesList) {
      var rulesFrag = document.createDocumentFragment();
      rules.forEach(function (r, idx) {
        var wp = lib.find(function (x) { return x.Id === r.WallpaperId; });
        var row = document.createElement('div');
        row.className = 'pl-item';
        row.style.justifyContent = 'space-between';
        row.innerHTML = '<span><b>' + escapeHtml(r.ProcessName) + '</b> → ' + escapeHtml(wp ? tPresetTitle(wp) : r.WallpaperId) + '</span>' +
          '<button class="btn btn-ghost" style="padding:3px 9px;font-size:11px;">✕</button>';
        row.querySelector('button').addEventListener('click', function () {
          var next = rules.slice();
          next.splice(idx, 1);
          var s = Object.assign({}, appState.Settings, { AppRules: next });
          appState.Settings = s;
          send('updateSettings', { settings: s });
          lastPlaylistsSig = '';
          renderPlaylists();
          showToast('Правило удалено');
        });
        rulesFrag.appendChild(row);
      });
      rulesList.innerHTML = '';
      rulesList.appendChild(rulesFrag);
    }
  }

  function renderSettings() {
    var s = appState.Settings;
    document.getElementById('setFullscreen').value = s.FullscreenAction || 'pause';
    document.getElementById('setFps').value = String(s.FpsLimit !== undefined ? s.FpsLimit : 60);
    document.getElementById('setPauseMax').checked = !!s.PauseOnMaximized;
    document.getElementById('setPauseBattery').checked = !!s.PauseOnBattery;
    document.getElementById('setAudioEnabled').checked = !!s.AudioReactiveEnabled;
    document.getElementById('setAudioSens').value = s.AudioSensitivity || 1.0;
    document.getElementById('setAudioSensVal').textContent = (s.AudioSensitivity || 1.0).toFixed(1);
    document.getElementById('setSpanMonitors').checked = !!s.SpanMonitors;
    document.getElementById('setAutostart').checked = !!s.StartWithWindows;
    document.getElementById('setMinimized').checked = !!s.StartMinimized;
    document.getElementById('setGlobalHotkeys').checked = s.GlobalHotkeysEnabled !== false;
    document.getElementById('setUpdateSource').value = s.UpdateSourceDir || 'C:\\gemini wok\\AuraWall';
    document.getElementById('setUpdateUrl').value = s.UpdateManifestUrl || 'https://api.github.com/repos/arturzezraru-oss/AuraWall/releases/latest';
    var auEl = document.getElementById('setAutoUpdate');
    if (auEl) auEl.checked = s.AutoUpdateEnabled !== false;
    document.getElementById('setLanguage').value = s.Language || 'ru';
    document.getElementById('setUiTheme').value = s.UiTheme || 'violet';
    var trEl = document.getElementById('setTransitionStyle');
    if (trEl) trEl.value = s.TransitionStyle || 'cinematic';
    var icEl = document.getElementById('setIdleCinema');
    if (icEl) icEl.value = String(s.IdleCinemaMinutes || 0);
    applyLanguage(s.Language || 'ru');
    applyUiTheme(s.UiTheme || 'violet');
  }

  function escapeHtml(str) {
    return String(str || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  }

  // === COMMAND PALETTE (Ctrl+K) ===
  var cmdBackdrop = document.getElementById('cmdBackdrop');
  var cmdInput = document.getElementById('cmdInput');
  var cmdList = document.getElementById('cmdList');
  var cmdItems = [];
  var cmdActiveIdx = 0;

  function buildCommandItems(query) {
    var q = (query || '').trim().toLowerCase();
    var monIdx = parseInt((document.getElementById('monitorSelect') && document.getElementById('monitorSelect').value) || '-1', 10);
    if (isNaN(monIdx)) monIdx = -1;

    var actions = [
      { label: tParam('Пауза / Продолжить обои'), tag: 'ACT', run: function () { send('togglePause'); } },
      { label: tParam('Включить / Выключить звук'), tag: 'ACT', run: function () { send('toggleMute'); } },
      { label: tParam('Следующие обои'), tag: 'ACT', run: function () { send('nextWallpaper'); } },
      { label: tParam('Случайные обои'), tag: 'ACT', run: function () { send('randomWallpaper'); } },
      { label: tParam('Перепривязать к рабочему столу'), tag: 'SYS', run: function () { send('reattach'); } },
      { label: tParam('Сделать PNG-снимок обоев'), tag: 'PNG', run: function () { send('captureSnapshot'); } },
      { label: 'Eco (15 FPS)', tag: 'FPS', run: function () { if (appState && appState.Settings) { var s = Object.assign({}, appState.Settings, { FpsLimit: 15 }); send('updateSettings', { settings: s }); showToast('ECO · 15 FPS'); } } },
      { label: 'Balanced (30 FPS)', tag: 'FPS', run: function () { if (appState && appState.Settings) { var s = Object.assign({}, appState.Settings, { FpsLimit: 30 }); send('updateSettings', { settings: s }); showToast('BALANCED · 30 FPS'); } } },
      { label: 'Ultra (60 FPS)', tag: 'FPS', run: function () { if (appState && appState.Settings) { var s = Object.assign({}, appState.Settings, { FpsLimit: 60 }); send('updateSettings', { settings: s }); showToast('ULTRA · 60 FPS'); } } },
      { label: getLangDict().navClock, tag: 'HUD', run: function () { var el = document.getElementById('clkEnabled'); if (el) { el.checked = !el.checked; el.dispatchEvent(new Event('change')); } } },
      { label: getLangDict().visTitle, tag: 'HUD', run: function () { var el = document.getElementById('visEnabled'); if (el) { el.checked = !el.checked; el.dispatchEvent(new Event('change')); } } },
      { label: getLangDict().sysHudTitle, tag: 'HUD', run: function () { var el = document.getElementById('sysHudEnabled'); if (el) { el.checked = !el.checked; el.dispatchEvent(new Event('change')); } } },
      { label: getLangDict().dimTitle, tag: 'HUD', run: function () { var el = document.getElementById('dimAutoNight'); if (el) { el.checked = !el.checked; el.dispatchEvent(new Event('change')); } } },
      { label: '⏮ Previous Track', tag: 'MEDIA', run: function () { send('mediaPrev'); } },
      { label: '⏯ Play / Pause', tag: 'MEDIA', run: function () { send('mediaPlayPause'); } },
      { label: '⏭ Next Track', tag: 'MEDIA', run: function () { send('mediaNext'); } },
      { label: getLangDict().wthRefreshBtn, tag: 'WEATHER', run: function () { send('refreshWeather'); } },
      { label: getLangDict().idleTitle, tag: 'CINEMA', run: function () { send('launchCinema'); } },
      { label: getLangDict().btnShortcuts, tag: 'SYS', run: function () { send('createShortcuts'); } },
      { label: getLangDict().btnCheckUpd, tag: 'UPD', run: function () { send('smartUpdate'); } },
      { label: tParam('Сжать оперативную память сейчас'), tag: 'RAM', run: function () { send('trimMemory'); } },
      { label: 'Gaming Mode', tag: 'PROFILE', run: function () { applyQuickProfile('gaming'); } },
      { label: 'Focus Studio', tag: 'PROFILE', run: function () { applyQuickProfile('focus'); } },
      { label: 'Cinema Ultra', tag: 'PROFILE', run: function () { applyQuickProfile('cinema'); } },
      { label: 'Audio Reactive', tag: 'PROFILE', run: function () { applyQuickProfile('party'); } },
      { label: tParam('Импортировать файл обоев...'), tag: 'IMPORT', run: function () { send('importFiles'); } }
    ];

    var wps = ((appState && appState.Library) || []).map(function (w) {
      var wt = tPresetTitle(w);
      return {
        label: wt || w.Id,
        tag: translateCategory(w.Category || w.Type || '').toUpperCase(),
        run: function () {
          selectedWpId = w.Id;
          send('applyWallpaper', { wallpaperId: w.Id, monitorIndex: monIdx });
          renderGrid();
          renderInspector();
          showToast(getLangDict().toastApplied + ': ' + wt);
        }
      };
    });

    var evalItems = [];
    if (q) {
      var mathRaw = q.replace(/^=\s*/, '').trim();
      if (/^[\d+\-*/().\s]+$/.test(mathRaw) && /[\d]/.test(mathRaw)) {
        try {
          var ans = Function('"use strict"; return (' + mathRaw + ')')();
          if (typeof ans === 'number' && isFinite(ans)) {
            var resStr = String(Math.round(ans * 10000) / 10000);
            evalItems.push({ label: '= ' + resStr, tag: 'CALC', run: function () { try { navigator.clipboard.writeText(resStr); } catch (e) {} showToast('= ' + resStr); } });
          }
        } catch (e) {}
      }
      var um = q.match(/^(-?[\d.]+)\s*(px|rem|gb|mb|c|f)\s+(?:to|in|->)\s+(px|rem|gb|mb|c|f)$/);
      if (um) {
        var val = parseFloat(um[1]), u1 = um[2], u2 = um[3], conv = null;
        if (u1 === 'px' && u2 === 'rem') conv = (val / 16).toFixed(3) + ' rem';
        else if (u1 === 'rem' && u2 === 'px') conv = (val * 16).toFixed(1) + ' px';
        else if (u1 === 'gb' && u2 === 'mb') conv = (val * 1024).toFixed(0) + ' MB';
        else if (u1 === 'mb' && u2 === 'gb') conv = (val / 1024).toFixed(3) + ' GB';
        else if (u1 === 'c' && u2 === 'f') conv = (val * 9 / 5 + 32).toFixed(1) + ' °F';
        else if (u1 === 'f' && u2 === 'c') conv = ((val - 32) * 5 / 9).toFixed(1) + ' °C';
        if (conv) evalItems.push({ label: um[1] + u1 + ' = ' + conv, tag: 'CONV', run: function () { try { navigator.clipboard.writeText(conv); } catch (e) {} showToast(conv); } });
      }
    }

    var all = evalItems.concat(wps, actions);
    if (!q) return all.slice(0, 14);
    return all.filter(function (x) {
      return x.tag === 'CALC' || x.tag === 'CONV' || x.label.toLowerCase().indexOf(q) !== -1 || x.tag.toLowerCase().indexOf(q) !== -1;
    }).slice(0, 16);
  }

  function renderCommandList() {
    if (!cmdList) return;
    cmdItems = buildCommandItems(cmdInput ? cmdInput.value : '');
    if (cmdActiveIdx >= cmdItems.length) cmdActiveIdx = 0;
    var cmdFrag = document.createDocumentFragment();
    cmdItems.forEach(function (item, idx) {
      var div = document.createElement('div');
      div.className = 'cmd-item' + (idx === cmdActiveIdx ? ' active' : '');
      div.innerHTML = '<span>' + escapeHtml(item.label) + '</span><span class="cmd-item-tag">' + escapeHtml(item.tag) + '</span>';
      div.addEventListener('mouseenter', function () {
        if (cmdActiveIdx === idx) return;
        var prev = cmdList.children[cmdActiveIdx];
        if (prev) prev.classList.remove('active');
        cmdActiveIdx = idx;
        div.classList.add('active');
      });
      div.addEventListener('click', function () {
        closeCommandPalette();
        item.run();
      });
      cmdFrag.appendChild(div);
    });
    cmdList.innerHTML = '';
    cmdList.appendChild(cmdFrag);
  }

  function updateCommandHighlight() {
    if (!cmdList) return;
    for (var i = 0; i < cmdList.children.length; i++) {
      cmdList.children[i].classList.toggle('active', i === cmdActiveIdx);
    }
    var activeEl = cmdList.children[cmdActiveIdx];
    if (activeEl && activeEl.scrollIntoView) activeEl.scrollIntoView({ block: 'nearest' });
  }

  function openCommandPalette() {
    if (!cmdBackdrop) return;
    cmdBackdrop.style.display = 'flex';
    cmdActiveIdx = 0;
    if (cmdInput) { cmdInput.value = ''; cmdInput.focus(); }
    renderCommandList();
  }
  function closeCommandPalette() {
    if (cmdBackdrop) cmdBackdrop.style.display = 'none';
  }
  if (cmdBackdrop) {
    cmdBackdrop.addEventListener('click', function (e) { if (e.target === cmdBackdrop) closeCommandPalette(); });
  }
  if (cmdInput) {
    var debouncedCmdSearch = debounce(function () { cmdActiveIdx = 0; renderCommandList(); }, 100);
    cmdInput.addEventListener('input', debouncedCmdSearch);
    cmdInput.addEventListener('keydown', function (e) {
      if (e.key === 'Escape') { e.preventDefault(); closeCommandPalette(); }
      else if (e.key === 'ArrowDown') { e.preventDefault(); if (cmdItems.length) { cmdActiveIdx = (cmdActiveIdx + 1) % cmdItems.length; updateCommandHighlight(); } }
      else if (e.key === 'ArrowUp') { e.preventDefault(); if (cmdItems.length) { cmdActiveIdx = (cmdActiveIdx - 1 + cmdItems.length) % cmdItems.length; updateCommandHighlight(); } }
      else if (e.key === 'Enter' && cmdItems[cmdActiveIdx]) { e.preventDefault(); var fn = cmdItems[cmdActiveIdx].run; closeCommandPalette(); fn(); }
    });
  }

  function applyQuickProfile(name) {
    if (!appState || !appState.Settings) return;
    var s = Object.assign({}, appState.Settings);
    var c = Object.assign({}, s.Clock || {});
    if (name === 'gaming') {
      s.FullscreenAction = 'pause';
      s.PauseOnMaximized = false;
      s.PauseOnBattery = true;
      s.FpsLimit = 30;
      s.TransitionStyle = 'fade';
      c.VisualizerEnabled = false;
      c.CursorEffect = 'none';
    } else if (name === 'focus') {
      s.FullscreenAction = 'pause';
      s.FpsLimit = 30;
      s.TransitionStyle = 'fade';
      c.Enabled = true;
      c.Style = 'glass';
      c.VisualizerEnabled = false;
      c.CursorEffect = 'none';
    } else if (name === 'cinema') {
      s.FullscreenAction = 'pause';
      s.FpsLimit = 60;
      s.TransitionStyle = 'cinematic';
      c.Enabled = false;
      c.VisualizerEnabled = false;
      c.CursorEffect = 'none';
    } else if (name === 'party') {
      s.FullscreenAction = 'mute';
      s.FpsLimit = 60;
      s.AudioReactiveEnabled = true;
      s.TransitionStyle = 'iris';
      c.VisualizerEnabled = true;
      c.VisualizerStyle = 'bars';
      c.CursorEffect = 'sparks';
    }
    s.Clock = c;
    appState.Settings = s;
    send('updateSettings', { settings: s });
    send('updateClock', { clock: c });
    renderSettings();
    renderClockStudio();
    showToast('Профиль активирован: ' + name.toUpperCase());
  }

  document.querySelectorAll('.profile-card').forEach(function (btn) {
    btn.addEventListener('click', function () { applyQuickProfile(btn.getAttribute('data-profile')); });
  });

  var btnCmdPalette = document.getElementById('btnCmdPalette');
  if (btnCmdPalette) btnCmdPalette.addEventListener('click', openCommandPalette);
  var btnTrimMemory = document.getElementById('btnTrimMemory');
  if (btnTrimMemory) btnTrimMemory.addEventListener('click', function () { send('trimMemory'); });
  var btnAddAppRule = document.getElementById('btnAddAppRule');
  if (btnAddAppRule) {
    btnAddAppRule.addEventListener('click', function () {
      if (!appState || !appState.Settings) return;
      var proc = (document.getElementById('ruleProcInput').value || '').trim().replace(/\.exe$/i, '');
      var wpId = document.getElementById('ruleWpSelect').value;
      if (!proc || !wpId) { showToast('Укажите имя процесса и обои'); return; }
      var rules = (appState.Settings.AppRules || []).slice();
      rules.push({ ProcessName: proc, WallpaperId: wpId });
      var s = Object.assign({}, appState.Settings, { AppRules: rules });
      appState.Settings = s;
      document.getElementById('ruleProcInput').value = '';
      send('updateSettings', { settings: s });
      renderPlaylists();
      showToast('Правило добавлено для ' + proc);
    });
  }

  var btnExportPkg = document.getElementById('btnExportPkg');
  if (btnExportPkg) {
    btnExportPkg.addEventListener('click', function () {
      if (selectedWpId) send('exportPackage', { id: selectedWpId });
    });
  }

  var btnMediaPrev = document.getElementById('btnMediaPrev');
  if (btnMediaPrev) btnMediaPrev.addEventListener('click', function () { send('mediaPrev'); });
  var btnMediaPlay = document.getElementById('btnMediaPlay');
  if (btnMediaPlay) btnMediaPlay.addEventListener('click', function () { send('mediaPlayPause'); });
  var btnMediaNext = document.getElementById('btnMediaNext');
  if (btnMediaNext) btnMediaNext.addEventListener('click', function () { send('mediaNext'); });
  var btnRefreshWeather = document.getElementById('btnRefreshWeather');
  if (btnRefreshWeather) btnRefreshWeather.addEventListener('click', function () { send('refreshWeather'); });

  var btnCreateShortcuts = document.getElementById('btnCreateShortcuts');
  if (btnCreateShortcuts) btnCreateShortcuts.addEventListener('click', function () { send('createShortcuts'); });

  // Version Badge & Settings button -> jump directly to "What's New" tab
  var verBadge = document.getElementById('appVersionBadge');
  if (verBadge) {
    verBadge.addEventListener('click', function () {
      var updNav = document.getElementById('navHiddenUpdates') || document.querySelector('.nav-item[data-tab="updates"]');
      if (updNav) updNav.click();
    });
  }
  var btnOpenChangelogTab = document.getElementById('btnOpenChangelogTab');
  if (btnOpenChangelogTab) {
    btnOpenChangelogTab.addEventListener('click', function () {
      var updNav = document.getElementById('navHiddenUpdates') || document.querySelector('.nav-item[data-tab="updates"]');
      if (updNav) updNav.click();
    });
  }
  var btnOpenSceneEditorPro = document.getElementById('btnOpenSceneEditorPro');
  if (btnOpenSceneEditorPro) {
    btnOpenSceneEditorPro.addEventListener('click', function () {
      var edNav = document.getElementById('navHiddenEditor') || document.querySelector('.nav-item[data-tab="editor"]');
      if (edNav) edNav.click();
    });
  }
  var btnUpdatesSmartSync = document.getElementById('btnUpdatesSmartSync');
  if (btnUpdatesSmartSync) {
    btnUpdatesSmartSync.addEventListener('click', function () {
      showToast('Проверка обновлений AuraWall...');
      send('smartUpdate');
    });
  }
  var monSelectEl = document.getElementById('monitorSelect');
  if (monSelectEl) {
    monSelectEl.addEventListener('change', function () { renderMonitorStrip(); });
  }

  // === DESKTOP OS MODULE (FENCES, PORTALS, FANCY DOCK, TOP BAR, TWM) ===
  var openFenceEditorId = null;
  var FENCE_SWATCHES = ['#38bdf8', '#a78bfa', '#34d399', '#fb7185', '#fbbf24', '#f8fafc'];

  function renderDesktopShell(force) {
    var sh = (appState && appState.Settings && appState.Settings.DesktopShell) || {};
    var shSig = (openFenceEditorId || '') + '|' + JSON.stringify(sh);
    if (!force && shSig === lastDesktopShellSig) return;
    lastDesktopShellSig = shSig;

    var fList = document.getElementById('fenceList');
    var targetSel = document.getElementById('sortRuleTarget');
    var rulesEl = document.getElementById('autoSortRulesList');
    var containers = sh.Containers || [];
    var boxById = {};
    if (fList) {
      var fFrag = document.createDocumentFragment();
      var tgtFrag = targetSel ? document.createDocumentFragment() : null;
      containers.forEach(function (c) {
        boxById[c.Id] = c;
        if (tgtFrag) {
          var opt = document.createElement('option');
          opt.value = c.Id; opt.textContent = c.Title;
          tgtFrag.appendChild(opt);
        }
        var acc = c.AccentColor || '#38bdf8';
        var isPortal = !!(c.Tabs && c.Tabs[0] && c.Tabs[0].Mode === 'portal');
        var modeTag = isPortal ? 'PORTAL' : 'FENCE';
        var itemCnt = (c.Tabs && c.Tabs[0] && c.Tabs[0].Items) ? c.Tabs[0].Items.length : 0;
        var isEditing = (openFenceEditorId === c.Id);

        var card = document.createElement('div');
        card.className = 'fence-card';
        card.style.borderColor = isEditing ? acc : '';

        var top = document.createElement('div');
        top.className = 'fence-card-top';
        top.innerHTML =
          '<div class="fence-card-meta">' +
            '<span class="fence-dot" style="background:' + escapeHtml(acc) + ';box-shadow:0 0 10px ' + escapeHtml(acc) + ';"></span>' +
            '<span class="fence-name">' + escapeHtml(c.Title) + '</span>' +
            '<span class="fence-badge">' + modeTag + (isPortal ? '' : (' · ' + itemCnt)) + '</span>' +
            '<span class="fence-dims">' + (c.Width || 340) + '×' + (c.Height || 280) + '</span>' +
          '</div>' +
          '<div class="fence-actions">' +
            '<button type="button" class="fence-ico-btn' + (c.ViewMode === 'list' ? ' active' : '') + '" data-act="view" title="Grid / List">' + (c.ViewMode === 'list' ? '☰' : '⊞') + '</button>' +
            '<button type="button" class="fence-ico-btn' + (c.RolledUp ? ' active' : '') + '" data-act="roll" title="Roll Up / Expand">' + (c.RolledUp ? '▸' : '▾') + '</button>' +
            '<button type="button" class="fence-ico-btn' + (c.Locked ? ' active' : '') + '" data-act="lock" title="Lock Position">' + (c.Locked ? '🔒' : '🔓') + '</button>' +
            '<button type="button" class="fence-ico-btn' + (isEditing ? ' active' : '') + '" data-act="edit" title="Customize">⚙</button>' +
            '<button type="button" class="fence-ico-btn danger" data-act="del" title="Delete">✕</button>' +
          '</div>';

        var viewBtn = top.querySelector('[data-act="view"]');
        viewBtn.addEventListener('click', function () {
          c.ViewMode = c.ViewMode === 'list' ? 'grid' : 'list';
          viewBtn.classList.toggle('active', c.ViewMode === 'list');
          viewBtn.textContent = c.ViewMode === 'list' ? '☰' : '⊞';
          send('updateFence', { id: c.Id, viewMode: c.ViewMode });
        });
        var rollBtn = top.querySelector('[data-act="roll"]');
        rollBtn.addEventListener('click', function () {
          c.RolledUp = !c.RolledUp;
          rollBtn.classList.toggle('active', !!c.RolledUp);
          rollBtn.textContent = c.RolledUp ? '▸' : '▾';
          send('updateFence', { id: c.Id, rolledUp: c.RolledUp });
        });
        var lockBtn = top.querySelector('[data-act="lock"]');
        lockBtn.addEventListener('click', function () {
          c.Locked = !c.Locked;
          lockBtn.classList.toggle('active', !!c.Locked);
          lockBtn.textContent = c.Locked ? '🔒' : '🔓';
          send('updateFence', { id: c.Id, locked: c.Locked });
        });
        top.querySelector('[data-act="edit"]').addEventListener('click', function () {
          openFenceEditorId = isEditing ? null : c.Id;
          renderDesktopShell(true);
        });
        top.querySelector('[data-act="del"]').addEventListener('click', function () {
          if (openFenceEditorId === c.Id) openFenceEditorId = null;
          send('deleteFence', { id: c.Id });
        });
        card.appendChild(top);

        if (isEditing) {
          var ed = document.createElement('div');
          ed.className = 'fence-editor';
          var swHtml = FENCE_SWATCHES.map(function (col) {
            return '<button type="button" class="fence-sw' + (col.toLowerCase() === acc.toLowerCase() ? ' active' : '') + '" data-col="' + col + '" style="background:' + col + ';"></button>';
          }).join('');
          ed.innerHTML =
            '<div class="fence-editor-row">' +
              '<div class="form-group"><label>Title</label><input type="text" class="input-field f-ed-title" value="' + escapeHtml(c.Title) + '" /></div>' +
              '<div class="form-group"><label>Accent</label><div class="fence-swatches">' + swHtml + '<input type="color" class="f-ed-col" value="' + escapeHtml(acc) + '" style="width:26px;height:22px;border:none;background:none;cursor:pointer;" /></div></div>' +
              '<div class="form-group"><label>Sort</label><select class="select-pill f-ed-sort"><option value="custom">Manual</option><option value="name">Name A–Z</option><option value="type">Type</option><option value="date">Date</option></select></div>' +
              '<div class="form-group"><label>Roll-Up</label><select class="select-pill f-ed-rollup"><option value="dblclick">Double Click</option><option value="hover">On Hover</option><option value="none">Off</option></select></div>' +
            '</div>' +
            '<div class="fence-editor-row">' +
              '<div class="form-group"><label>Opacity <span class="f-op-v">' + (c.Opacity || 82) + '%</span></label><input type="range" class="f-ed-op" min="30" max="96" value="' + (c.Opacity || 82) + '" /></div>' +
              '<div class="form-group"><label>Icon Size <span class="f-ico-v">' + (c.IconSize || 42) + 'px</span></label><input type="range" class="f-ed-ico" min="28" max="64" value="' + (c.IconSize || 42) + '" /></div>' +
              '<div class="form-group"><label>Radius <span class="f-rad-v">' + (c.BorderRadius || 18) + 'px</span></label><input type="range" class="f-ed-rad" min="8" max="26" value="' + (c.BorderRadius || 18) + '" /></div>' +
            '</div>';

          ed.querySelector('.f-ed-sort').value = c.SortBy || 'custom';
          ed.querySelector('.f-ed-rollup').value = c.RollUpMode || 'dblclick';

          ed.querySelector('.f-ed-title').addEventListener('change', function (ev) {
            var v = ev.target.value.trim();
            if (v) send('updateFence', { id: c.Id, title: v });
          });
          ed.querySelectorAll('.fence-sw').forEach(function (sw) {
            sw.addEventListener('click', function () {
              send('updateFence', { id: c.Id, accentColor: sw.getAttribute('data-col') });
            });
          });
          ed.querySelector('.f-ed-col').addEventListener('change', function (ev) {
            send('updateFence', { id: c.Id, accentColor: ev.target.value });
          });
          ed.querySelector('.f-ed-sort').addEventListener('change', function (ev) {
            send('updateFence', { id: c.Id, sortBy: ev.target.value });
          });
          ed.querySelector('.f-ed-rollup').addEventListener('change', function (ev) {
            send('updateFence', { id: c.Id, rollUpMode: ev.target.value });
          });
          var opR = ed.querySelector('.f-ed-op'), icoR = ed.querySelector('.f-ed-ico'), radR = ed.querySelector('.f-ed-rad');
          opR.addEventListener('input', function () { ed.querySelector('.f-op-v').textContent = opR.value + '%'; });
          opR.addEventListener('change', function () { send('updateFence', { id: c.Id, opacity: parseInt(opR.value, 10) }); });
          icoR.addEventListener('input', function () { ed.querySelector('.f-ico-v').textContent = icoR.value + 'px'; });
          icoR.addEventListener('change', function () { send('updateFence', { id: c.Id, iconSize: parseInt(icoR.value, 10) }); });
          radR.addEventListener('input', function () { ed.querySelector('.f-rad-v').textContent = radR.value + 'px'; });
          radR.addEventListener('change', function () { send('updateFence', { id: c.Id, borderRadius: parseInt(radR.value, 10) }); });

          card.appendChild(ed);
        }
        fFrag.appendChild(card);
      });
      fList.innerHTML = '';
      fList.appendChild(fFrag);
      if (targetSel && tgtFrag) { targetSel.innerHTML = ''; targetSel.appendChild(tgtFrag); }
    }
    if (rulesEl) {
      var rFrag = document.createDocumentFragment();
      (sh.AutoSortRules || []).forEach(function (r) {
        var chip = document.createElement('span');
        chip.className = 'sort-rule-chip';
        var tgtName = (boxById[r.TargetContainerId] && boxById[r.TargetContainerId].Title) || 'Container';
        var cond = [r.Extensions, r.Keyword].filter(Boolean).join(' · ');
        chip.innerHTML = '<code>' + escapeHtml(cond || '*') + '</code> → <b>' + escapeHtml(tgtName) + '</b><button type="button" class="sort-rule-del" title="Remove">✕</button>';
        chip.querySelector('.sort-rule-del').addEventListener('click', function () {
          send('deleteAutoSortRule', { id: r.Id });
        });
        rFrag.appendChild(chip);
      });
      rulesEl.innerHTML = '';
      rulesEl.appendChild(rFrag);
    }
    var deskTab = document.getElementById('tab-desktop');
    if (deskTab) syncRangesIn(deskTab);
    var dk = sh.Dock || {};
    var tb = sh.TopBar || {};
    var tw = sh.Twm || {};
    if (document.getElementById('dockEnabled')) document.getElementById('dockEnabled').checked = !!dk.Enabled;
    if (document.getElementById('topBarEnabled')) document.getElementById('topBarEnabled').checked = !!tb.Enabled;
    if (document.getElementById('dockShowRunning')) document.getElementById('dockShowRunning').checked = dk.ShowRunningApps !== false;
    if (document.getElementById('dockHideTaskbar')) document.getElementById('dockHideTaskbar').checked = !!dk.HideWindowsTaskbar;
    if (document.getElementById('dockReserveWorkArea')) document.getElementById('dockReserveWorkArea').checked = (tb.ReserveWorkArea !== false);
    if (document.getElementById('dockPosition')) document.getElementById('dockPosition').value = dk.Position || 'bottom';
    if (document.getElementById('dockVisibility')) document.getElementById('dockVisibility').value = dk.Visibility || 'floating';
    if (document.getElementById('dockMagnify')) document.getElementById('dockMagnify').value = dk.Magnification || 1.55;
    if (document.getElementById('dockMagVal')) document.getElementById('dockMagVal').textContent = (dk.Magnification || 1.55) + '×';
    if (document.getElementById('dockIconSize')) document.getElementById('dockIconSize').value = dk.IconSize || 44;
    if (document.getElementById('dockSizeVal')) document.getElementById('dockSizeVal').textContent = (dk.IconSize || 44) + 'px';
    if (document.getElementById('dockOpacity')) document.getElementById('dockOpacity').value = dk.Opacity || 85;
    if (document.getElementById('dockOpVal')) document.getElementById('dockOpVal').textContent = (dk.Opacity || 85) + '%';
    if (document.getElementById('dockRadius')) document.getElementById('dockRadius').value = dk.CornerRadius || 20;
    if (document.getElementById('dockRadVal')) document.getElementById('dockRadVal').textContent = (dk.CornerRadius || 20) + 'px';
    if (document.getElementById('dockGlow')) document.getElementById('dockGlow').value = dk.GlowIntensity !== undefined ? dk.GlowIntensity : 65;
    if (document.getElementById('dockGlowVal')) document.getElementById('dockGlowVal').textContent = (dk.GlowIntensity !== undefined ? dk.GlowIntensity : 65) + '%';
    if (document.getElementById('shellAccentColor')) {
      document.getElementById('shellAccentColor').value = dk.AccentColor || '#38bdf8';
      if (dk.AccentColor) document.documentElement.style.setProperty('--accent', dk.AccentColor);
    }
    var dItemsEl = document.getElementById('dockItemsList');
    if (dItemsEl) {
      dItemsEl.innerHTML = '';
      (dk.Items || []).forEach(function (it) {
        if (it.IsSeparator) return;
        var chip = document.createElement('span');
        chip.className = 'pl-item';
        chip.style.cssText = 'padding:3px 9px;font-size:11px;gap:6px;';
        chip.innerHTML = '<span>' + escapeHtml(it.Title || 'App') + '</span><button class="btn btn-ghost" style="padding:0 4px;font-size:11px;">✕</button>';
        chip.querySelector('button').addEventListener('click', function () { send('removeDockApp', { id: it.Id }); });
        dItemsEl.appendChild(chip);
      });
    }
    var wg = sh.Widgets || {};
    if (document.getElementById('wgtCalendar')) document.getElementById('wgtCalendar').checked = !!wg.ShowCalendar;
    if (document.getElementById('wgtWeatherSys')) document.getElementById('wgtWeatherSys').checked = !!wg.ShowWeatherSys;
    if (document.getElementById('wgtMediaCard')) document.getElementById('wgtMediaCard').checked = !!wg.ShowMediaCard;
    if (document.getElementById('twmLayout')) document.getElementById('twmLayout').value = tw.Layout || 'bsp';
    if (document.getElementById('twmGap')) document.getElementById('twmGap').value = tw.InnerGap !== undefined ? tw.InnerGap : 10;
    if (document.getElementById('twmGapVal')) document.getElementById('twmGapVal').textContent = (tw.InnerGap !== undefined ? tw.InnerGap : 10) + 'px';
  }

  function saveDesktopShellForm() {
    if (!appState || !appState.Settings) return;
    var sh = Object.assign({}, appState.Settings.DesktopShell || {});
    var accCol = (document.getElementById('shellAccentColor') && document.getElementById('shellAccentColor').value) || '#38bdf8';
    sh.Dock = Object.assign({}, sh.Dock || {}, {
      Enabled: !!(document.getElementById('dockEnabled') && document.getElementById('dockEnabled').checked),
      ShowRunningApps: !!(document.getElementById('dockShowRunning') && document.getElementById('dockShowRunning').checked),
      HideWindowsTaskbar: !!(document.getElementById('dockHideTaskbar') && document.getElementById('dockHideTaskbar').checked),
      ReserveWorkArea: !!(document.getElementById('dockReserveWorkArea') && document.getElementById('dockReserveWorkArea').checked),
      Position: (document.getElementById('dockPosition') && document.getElementById('dockPosition').value) || 'bottom',
      Visibility: (document.getElementById('dockVisibility') && document.getElementById('dockVisibility').value) || 'floating',
      Magnification: parseFloat((document.getElementById('dockMagnify') && document.getElementById('dockMagnify').value) || '1.55') || 1.55,
      IconSize: parseInt((document.getElementById('dockIconSize') && document.getElementById('dockIconSize').value) || '44', 10) || 44,
      Opacity: parseInt((document.getElementById('dockOpacity') && document.getElementById('dockOpacity').value) || '85', 10) || 85,
      CornerRadius: parseInt((document.getElementById('dockRadius') && document.getElementById('dockRadius').value) || '20', 10) || 20,
      GlowIntensity: parseInt((document.getElementById('dockGlow') && document.getElementById('dockGlow').value) || '65', 10),
      AccentColor: accCol
    });
    sh.TopBar = Object.assign({}, sh.TopBar || {}, {
      Enabled: !!(document.getElementById('topBarEnabled') && document.getElementById('topBarEnabled').checked),
      ReserveWorkArea: !!(document.getElementById('dockReserveWorkArea') && document.getElementById('dockReserveWorkArea').checked),
      AccentColor: accCol
    });
    sh.Widgets = Object.assign({}, sh.Widgets || {}, {
      ShowCalendar: !!(document.getElementById('wgtCalendar') && document.getElementById('wgtCalendar').checked),
      ShowWeatherSys: !!(document.getElementById('wgtWeatherSys') && document.getElementById('wgtWeatherSys').checked),
      ShowMediaCard: !!(document.getElementById('wgtMediaCard') && document.getElementById('wgtMediaCard').checked)
    });
    var gapVal = parseInt((document.getElementById('twmGap') && document.getElementById('twmGap').value) || '10', 10);
    sh.Twm = Object.assign({}, sh.Twm || {}, {
      Layout: (document.getElementById('twmLayout') && document.getElementById('twmLayout').value) || 'bsp',
      InnerGap: isNaN(gapVal) ? 10 : gapVal,
      OuterGap: isNaN(gapVal) ? 12 : gapVal + 2
    });
    appState.Settings.DesktopShell = sh;
    send('updateDesktopShell', { shell: sh });
    showToast(getLangDict().toastSaved || 'Saved');
  }

  var btnCrFence = document.getElementById('btnCreateFence');
  if (btnCrFence) btnCrFence.addEventListener('click', function () {
    var inp = document.getElementById('fenceNewTitle');
    var t = (inp && inp.value.trim()) || 'Apps';
    if (inp) inp.value = '';
    send('createFence', { title: t, mode: 'manual' });
  });
  var btnCrPortal = document.getElementById('btnCreatePortal');
  if (btnCrPortal) btnCrPortal.addEventListener('click', function () {
    var inp = document.getElementById('fenceNewTitle');
    var t = (inp && inp.value.trim()) || '';
    if (inp) inp.value = '';
    send('createFence', { title: t, mode: 'portal' });
  });
  document.querySelectorAll('.fence-tpl-chip').forEach(function (chip) {
    chip.addEventListener('click', function () {
      var lbl = chip.querySelector('span');
      var title = (lbl && lbl.textContent.trim()) || 'Apps';
      var col = chip.getAttribute('data-col') || '#38bdf8';
      var ext = chip.getAttribute('data-ext') || '';
      var portal = chip.getAttribute('data-portal') || '';
      if (portal) {
        send('createFence', { title: title, mode: 'portal', portalPath: portal, accentColor: col, viewMode: 'list' });
      } else {
        send('createFence', { title: title, mode: 'manual', accentColor: col, ruleExtensions: ext });
      }
      showToast('+ ' + title);
    });
  });
  var btnQHide = document.getElementById('btnToggleQuickHide');
  if (btnQHide) btnQHide.addEventListener('click', function () { send('toggleQuickHide'); });
  var btnAddSR = document.getElementById('btnAddSortRule');
  if (btnAddSR) btnAddSR.addEventListener('click', function () {
    var ext = (document.getElementById('sortRuleExt') && document.getElementById('sortRuleExt').value) || '';
    var kw = (document.getElementById('sortRuleKw') && document.getElementById('sortRuleKw').value) || '';
    var tgt = (document.getElementById('sortRuleTarget') && document.getElementById('sortRuleTarget').value) || '';
    send('addAutoSortRule', { extensions: ext, keyword: kw, containerId: tgt });
  });
  var btnRunSR = document.getElementById('btnRunAutoSort');
  if (btnRunSR) btnRunSR.addEventListener('click', function () { send('runAutoSort'); });
  var btnTile = document.getElementById('btnTileNow');
  if (btnTile) btnTile.addEventListener('click', function () { saveDesktopShellForm(); send('tileWindowsNow'); });
  var btnSaveSh = document.getElementById('btnSaveDesktopShell');
  if (btnSaveSh) btnSaveSh.addEventListener('click', saveDesktopShellForm);
  var btnExpWs = document.getElementById('btnExportWorkspace');
  if (btnExpWs) btnExpWs.addEventListener('click', function () { send('exportWorkspacePreset'); });
  var btnImpWs = document.getElementById('btnImportWorkspace');
  if (btnImpWs) btnImpWs.addEventListener('click', function () { send('importWorkspacePreset'); });
  var btnAddDock = document.getElementById('btnAddDockApp');
  if (btnAddDock) btnAddDock.addEventListener('click', function () { send('addDockApp'); });
  ['dockEnabled', 'topBarEnabled', 'dockShowRunning', 'dockHideTaskbar', 'dockReserveWorkArea', 'dockPosition', 'dockVisibility', 'twmLayout', 'wgtCalendar', 'wgtWeatherSys', 'wgtMediaCard'].forEach(function (id) {
    var el = document.getElementById(id);
    if (el) el.addEventListener('change', function () {
      if (id === 'dockEnabled' && el.checked) {
        var ht = document.getElementById('dockHideTaskbar');
        if (ht) ht.checked = true;
      }
      saveDesktopShellForm();
    });
  });
  var accInp = document.getElementById('shellAccentColor');
  if (accInp) accInp.addEventListener('change', function () {
    document.documentElement.style.setProperty('--accent', accInp.value);
    saveDesktopShellForm();
  });
  document.querySelectorAll('.shell-swatch').forEach(function (sw) {
    sw.addEventListener('click', function () {
      var col = sw.getAttribute('data-col');
      if (accInp) accInp.value = col;
      document.documentElement.style.setProperty('--accent', col);
      saveDesktopShellForm();
    });
  });
  var SHELL_PRESETS = {
    seelen:  { dock: true, topBar: true, pos: 'left',   vis: 'floating', mag: 1.45, sz: 42, op: 88, rad: 18, glow: 70, col: '#e3008c', cal: false, wth: false, med: false },
    macos:   { dock: true, topBar: true, pos: 'bottom', vis: 'floating', mag: 1.65, sz: 46, op: 76, rad: 22, glow: 55, col: '#38bdf8', cal: true,  wth: false, med: true  },
    cyber:   { dock: true, topBar: true, pos: 'bottom', vis: 'always',   mag: 1.60, sz: 46, op: 85, rad: 16, glow: 100, col: '#8b5cf6', cal: false, wth: true,  med: true  },
    minimal: { dock: true, topBar: true, pos: 'bottom', vis: 'smart',    mag: 1.35, sz: 40, op: 70, rad: 24, glow: 25, col: '#10b981', cal: false, wth: false, med: false }
  };
  document.querySelectorAll('.shell-preset-btn').forEach(function (btn) {
    btn.addEventListener('click', function () {
      var p = SHELL_PRESETS[btn.getAttribute('data-preset')];
      if (!p) return;
      if (document.getElementById('dockEnabled')) document.getElementById('dockEnabled').checked = p.dock;
      if (document.getElementById('topBarEnabled')) document.getElementById('topBarEnabled').checked = p.topBar;
      if (document.getElementById('dockHideTaskbar')) document.getElementById('dockHideTaskbar').checked = true;
      if (document.getElementById('dockPosition')) document.getElementById('dockPosition').value = p.pos;
      if (document.getElementById('dockVisibility')) document.getElementById('dockVisibility').value = p.vis;
      if (document.getElementById('dockMagnify')) { document.getElementById('dockMagnify').value = p.mag; if (document.getElementById('dockMagVal')) document.getElementById('dockMagVal').textContent = p.mag + '×'; }
      if (document.getElementById('dockIconSize')) { document.getElementById('dockIconSize').value = p.sz; if (document.getElementById('dockSizeVal')) document.getElementById('dockSizeVal').textContent = p.sz + 'px'; }
      if (document.getElementById('dockOpacity')) { document.getElementById('dockOpacity').value = p.op; if (document.getElementById('dockOpVal')) document.getElementById('dockOpVal').textContent = p.op + '%'; }
      if (document.getElementById('dockRadius')) { document.getElementById('dockRadius').value = p.rad; if (document.getElementById('dockRadVal')) document.getElementById('dockRadVal').textContent = p.rad + 'px'; }
      if (document.getElementById('dockGlow')) { document.getElementById('dockGlow').value = p.glow; if (document.getElementById('dockGlowVal')) document.getElementById('dockGlowVal').textContent = p.glow + '%'; }
      if (accInp) accInp.value = p.col;
      document.documentElement.style.setProperty('--accent', p.col);
      if (document.getElementById('wgtCalendar')) document.getElementById('wgtCalendar').checked = p.cal;
      if (document.getElementById('wgtWeatherSys')) document.getElementById('wgtWeatherSys').checked = p.wth;
      if (document.getElementById('wgtMediaCard')) document.getElementById('wgtMediaCard').checked = p.med;
      saveDesktopShellForm();
    });
  });
  var dsSlider = document.getElementById('dockIconSize');
  if (dsSlider) { dsSlider.addEventListener('input', function () { if (document.getElementById('dockSizeVal')) document.getElementById('dockSizeVal').textContent = dsSlider.value + 'px'; }); dsSlider.addEventListener('change', saveDesktopShellForm); }
  var doSlider = document.getElementById('dockOpacity');
  if (doSlider) { doSlider.addEventListener('input', function () { if (document.getElementById('dockOpVal')) document.getElementById('dockOpVal').textContent = doSlider.value + '%'; }); doSlider.addEventListener('change', saveDesktopShellForm); }
  var drSlider = document.getElementById('dockRadius');
  if (drSlider) { drSlider.addEventListener('input', function () { if (document.getElementById('dockRadVal')) document.getElementById('dockRadVal').textContent = drSlider.value + 'px'; }); drSlider.addEventListener('change', saveDesktopShellForm); }
  var dgSlider = document.getElementById('dockGlow');
  if (dgSlider) { dgSlider.addEventListener('input', function () { if (document.getElementById('dockGlowVal')) document.getElementById('dockGlowVal').textContent = dgSlider.value + '%'; }); dgSlider.addEventListener('change', saveDesktopShellForm); }
  var dmSlider = document.getElementById('dockMagnify');
  if (dmSlider) dmSlider.addEventListener('input', function () {
    if (document.getElementById('dockMagVal')) document.getElementById('dockMagVal').textContent = dmSlider.value + '×';
  });
  var tgSlider = document.getElementById('twmGap');
  if (tgSlider) tgSlider.addEventListener('input', function () {
    if (document.getElementById('twmGapVal')) document.getElementById('twmGapVal').textContent = tgSlider.value + 'px';
  });

  // === INTERACTIVE SELECTIVE BLUR BRUSH MASK EDITOR ===
  var brushCv = document.getElementById('focusBrushCanvas');
  var brushCtx = brushCv ? brushCv.getContext('2d') : null;
  var brushEraseMode = false;
  var brushPainting = false;
  if (brushCv && brushCtx) {
    var commitBrushMask = function () {
      if (!selectedWpId || !appState) return;
      var wp = (appState.Library || []).find(function (x) { return x.Id === selectedWpId; });
      if (!wp) return;
      var dataUrl = brushCv.toDataURL('image/png');
      wp.Params = Object.assign({}, wp.Params, { focusMaskData: dataUrl });
      send('updateParams', { wallpaperId: wp.Id, params: { focusMaskData: dataUrl } });
    };
    var paintAt = function (e) {
      var r = brushCv.getBoundingClientRect();
      var x = ((e.clientX - r.left) / Math.max(1, r.width)) * brushCv.width;
      var y = ((e.clientY - r.top) / Math.max(1, r.height)) * brushCv.height;
      brushCtx.save();
      brushCtx.globalCompositeOperation = brushEraseMode ? 'destination-out' : 'source-over';
      var grad = brushCtx.createRadialGradient(x, y, 2, x, y, 18);
      grad.addColorStop(0, 'rgba(255,255,255,0.95)');
      grad.addColorStop(1, 'rgba(255,255,255,0)');
      brushCtx.fillStyle = grad;
      brushCtx.beginPath(); brushCtx.arc(x, y, 18, 0, Math.PI * 2); brushCtx.fill();
      brushCtx.restore();
    };
    brushCv.addEventListener('pointerdown', function (e) { brushPainting = true; paintAt(e); });
    window.addEventListener('pointermove', function (e) { if (brushPainting) paintAt(e); });
    window.addEventListener('pointerup', function () { if (brushPainting) { brushPainting = false; commitBrushMask(); } });
    var bp = document.getElementById('btnBrushPaint');
    var be = document.getElementById('btnBrushErase');
    var bc = document.getElementById('btnBrushClear');
    if (bp) bp.addEventListener('click', function () { brushEraseMode = false; bp.className = 'btn btn-primary'; if (be) be.className = 'btn btn-ghost'; });
    if (be) be.addEventListener('click', function () { brushEraseMode = true; be.className = 'btn btn-primary'; if (bp) bp.className = 'btn btn-ghost'; });
    if (bc) bc.addEventListener('click', function () { brushCtx.clearRect(0, 0, brushCv.width, brushCv.height); commitBrushMask(); });
  }

  // === OFFLINE FILE CONVERTER (PHASE 1 MVP) ===
  var convSelectedFiles = [];
  var convTargets = [];
  var convChosenTarget = '';

  function fmtBytes(b) {
    if (!b || b <= 0) return '0 B';
    if (b < 1024) return b + ' B';
    if (b < 1048576) return (b / 1024).toFixed(1) + ' KB';
    return (b / 1048576).toFixed(2) + ' MB';
  }

  function renderConverterInspected(files, targets) {
    convSelectedFiles = files || [];
    convTargets = targets || [];
    var ws = document.getElementById('convWorkspace');
    var sum = document.getElementById('convSelectedSummary');
    var chips = document.getElementById('convFileChips');
    var pills = document.getElementById('convTargetPills');
    var hint = document.getElementById('convRouteHint');
    if (!ws) return;
    if (convSelectedFiles.length === 0) {
      ws.style.display = 'none';
      return;
    }
    ws.style.display = 'block';
    if (sum) sum.textContent = convSelectedFiles.length + ' file(s) ready';
    if (chips) {
      var chipFrag = document.createDocumentFragment();
      convSelectedFiles.slice(0, 40).forEach(function (f) {
        var c = document.createElement('span');
        c.className = 'conv-file-chip';
        c.innerHTML = '<b>' + escapeHtml(f.ext || '?') + '</b><span>' + escapeHtml(f.name) + '</span><span style="opacity:0.55;">' + fmtBytes(f.bytes) + '</span>';
        chipFrag.appendChild(c);
      });
      if (convSelectedFiles.length > 40) {
        var more = document.createElement('span');
        more.className = 'conv-file-chip';
        more.textContent = '+' + (convSelectedFiles.length - 40) + ' more';
        chipFrag.appendChild(more);
      }
      chips.innerHTML = '';
      chips.appendChild(chipFrag);
    }
    convChosenTarget = '';
    if (pills) {
      var pillFrag = document.createDocumentFragment();
      var firstReadyBtn = null;
      convTargets.forEach(function (t, idx) {
        var b = document.createElement('button');
        b.type = 'button';
        b.className = 'conv-fmt-pill' + (t.EngineReady ? '' : ' needs-eng');
        var engTag = t.RequiredEngine && t.RequiredEngine !== 'builtin' ? (' <small>' + escapeHtml(t.RequiredEngine.toUpperCase()) + (t.EngineReady ? '' : ' ↓') + '</small>') : '';
        b.innerHTML = '.' + escapeHtml(t.Label) + engTag;
        b.addEventListener('click', function () {
          convChosenTarget = t.Ext;
          pills.querySelectorAll('.conv-fmt-pill').forEach(function (el) { el.classList.remove('active'); });
          b.classList.add('active');
          if (hint) {
            var chain = (t.Route || []).join(' → ');
            hint.textContent = chain + (t.EngineReady ? '  ✓ Ready' : ('  ⚠ Install ' + (t.RequiredEngine || '').toUpperCase() + ' below'));
          }
        });
        pillFrag.appendChild(b);
        if (idx === 0 && t.EngineReady) firstReadyBtn = b;
      });
      pills.innerHTML = '';
      pills.appendChild(pillFrag);
      if (firstReadyBtn) firstReadyBtn.click();
      else if (pills.firstChild) pills.firstChild.click();
    }
    syncRangesIn(ws);
  }

  function renderConverterQueue(jobs) {
    var sec = document.getElementById('convQueueSection');
    var list = document.getElementById('convQueueList');
    if (!sec || !list) return;
    if (!jobs || jobs.length === 0) {
      sec.style.display = 'none';
      return;
    }
    sec.style.display = 'block';
    var qFrag = document.createDocumentFragment();
    jobs.forEach(function (j) {
      var row = document.createElement('div');
      row.className = 'conv-job-row ' + (j.Status || 'queued');
      var pctRatio = Math.max(0, Math.min(1, (j.Progress || 0) / 100)).toFixed(3);
      var stLabel = j.Status === 'done' ? ('✓ ' + fmtBytes(j.OutputBytes)) : (j.Status === 'error' ? '✕ Error' : (j.Progress + '%'));
      var revealBtn = (j.Status === 'done' && j.OutputPath)
        ? '<button type="button" class="btn btn-ghost conv-rev-btn" style="padding:3px 9px;font-size:11px;">📂</button>'
        : '';
      row.innerHTML =
        '<div class="conv-job-top">' +
          '<div style="min-width:0;display:flex;align-items:center;gap:8px;">' +
            '<span class="conv-job-name" title="' + escapeHtml(j.FileName) + '">' + escapeHtml(j.FileName) + '</span>' +
            '<span class="conv-job-route">' + escapeHtml(j.RouteText || '') + '</span>' +
          '</div>' +
          '<div style="display:flex;align-items:center;gap:8px;flex-shrink:0;">' +
            '<span style="font-family:var(--font-hud);font-size:11px;color:var(--text-secondary);">' + escapeHtml(stLabel) + '</span>' +
            revealBtn +
          '</div>' +
        '</div>' +
        '<div class="conv-job-bar"><i style="transform:scaleX(' + pctRatio + ');"></i></div>' +
        (j.ErrorMessage ? ('<div class="conv-job-err">' + escapeHtml(j.ErrorMessage) + '</div>') : '');
      var rb = row.querySelector('.conv-rev-btn');
      if (rb) rb.addEventListener('click', function () { send('converterRevealFile', { path: j.OutputPath }); });
      qFrag.appendChild(row);
    });
    list.innerHTML = '';
    list.appendChild(qFrag);
  }

  function renderConverterEngines(engines, totalFormats) {
    var cnt = document.getElementById('convFormatCount');
    if (cnt && totalFormats) cnt.textContent = totalFormats + '+';
    var grid = document.getElementById('convEnginesGrid');
    if (!grid) return;
    var engFrag = document.createDocumentFragment();
    (engines || []).forEach(function (eng) {
      var card = document.createElement('div');
      card.className = 'conv-eng-card';
      var badgeCls = eng.Installed ? 'ok' : 'miss';
      var badgeTxt = eng.Installed ? 'READY' : (eng.IsDownloading ? (eng.DownloadProgress + '%') : 'NOT INSTALLED');
      var actionHtml = '';
      if (eng.IsDownloading) {
        var dlRatio = Math.max(0, Math.min(1, (eng.DownloadProgress || 0) / 100)).toFixed(3);
        actionHtml =
          '<div class="conv-job-bar"><i style="transform:scaleX(' + dlRatio + ');"></i></div>' +
          '<div style="font-family:var(--font-hud);font-size:10.5px;color:var(--neon-cyan);">' + escapeHtml(eng.DownloadSpeed || '') + (eng.DownloadEta ? (' · ETA ' + escapeHtml(eng.DownloadEta)) : '') + '</div>';
      } else if (!eng.Installed) {
        actionHtml = '<button type="button" class="btn btn-ghost conv-eng-inst" style="padding:5px 11px;font-size:11.5px;align-self:flex-start;">' + (eng.CanAutoInstall ? '↓ Download On-Demand' : '↗ Official Download') + '</button>';
      }
      card.innerHTML =
        '<div class="conv-eng-top">' +
          '<span class="conv-eng-name">' + escapeHtml(eng.Name) + '</span>' +
          '<span class="conv-eng-badge ' + badgeCls + '">' + escapeHtml(badgeTxt) + '</span>' +
        '</div>' +
        '<div class="conv-eng-desc">' + escapeHtml(eng.Description || '') + '</div>' +
        actionHtml;
      var ib = card.querySelector('.conv-eng-inst');
      if (ib) ib.addEventListener('click', function () { send('converterInstallEngine', { engineId: eng.Id }); });
      engFrag.appendChild(card);
    });
    grid.innerHTML = '';
    grid.appendChild(engFrag);
  }

  function gatherConverterPayload(aggMode) {
    var paths = convSelectedFiles.map(function (f) { return f.path; });
    var pwdEl = document.getElementById('convArchivePass');
    var pwdVal = pwdEl ? pwdEl.value : '';
    if (pwdEl && pwdVal) pwdEl.value = ''; // clear immediately from UI memory
    return {
      paths: paths,
      targetFormat: convChosenTarget,
      aggregateMode: aggMode || '',
      quality: parseInt((document.getElementById('convQuality') && document.getElementById('convQuality').value) || '88', 10) || 88,
      maxWidth: parseInt((document.getElementById('convMaxWidth') && document.getElementById('convMaxWidth').value) || '0', 10) || 0,
      rotateDeg: parseInt((document.getElementById('convRotate') && document.getElementById('convRotate').value) || '0', 10) || 0,
      pdfNUp: parseInt((document.getElementById('convPdfNUp') && document.getElementById('convPdfNUp').value) || '0', 10) || 0,
      archivePassword: pwdVal,
      grayscale: !!(document.getElementById('convGray') && document.getElementById('convGray').checked),
      flipH: !!(document.getElementById('convFlipH') && document.getElementById('convFlipH').checked),
      stripMetadata: !!(document.getElementById('convStripMeta') && document.getElementById('convStripMeta').checked),
      preserveDate: !!(document.getElementById('convPreserveDate') && document.getElementById('convPreserveDate').checked),
      moveToTrash: !!(document.getElementById('convMoveTrash') && document.getElementById('convMoveTrash').checked)
    };
  }

  var convDz = document.getElementById('convDropZone');
  if (convDz) convDz.addEventListener('click', function () { send('converterPickFiles'); });
  var btnConvPick = document.getElementById('btnConvPickFiles');
  if (btnConvPick) btnConvPick.addEventListener('click', function () { send('converterPickFiles'); });
  var btnConvRad = document.getElementById('btnConvOpenRadial');
  if (btnConvRad) btnConvRad.addEventListener('click', function () {
    send('converterOpenRadial', { paths: convSelectedFiles.map(function (f) { return f.path; }) });
  });
  var btnConvImgEd = document.getElementById('btnConvOpenImageStudio');
  if (btnConvImgEd) btnConvImgEd.addEventListener('click', function () {
    send('converterOpenImageStudio', { paths: convSelectedFiles.map(function (f) { return f.path; }) });
  });
  var btnConvVidEd = document.getElementById('btnConvOpenVideoStudio');
  if (btnConvVidEd) btnConvVidEd.addEventListener('click', function () {
    send('converterOpenVideoStudio', { paths: convSelectedFiles.map(function (f) { return f.path; }) });
  });
  var btnConvWhisper = document.getElementById('btnConvWhisper');
  if (btnConvWhisper) btnConvWhisper.addEventListener('click', function () {
    var first = convSelectedFiles.length > 0 ? convSelectedFiles[0].path : '';
    send('converterWhisperSrt', { path: first, lang: 'auto' });
  });
  var btnConvTranslate = document.getElementById('btnConvTranslate');
  if (btnConvTranslate) btnConvTranslate.addEventListener('click', function () {
    var first = convSelectedFiles.length > 0 ? convSelectedFiles[0].path : '';
    var ep = (document.getElementById('convAiEndpoint') && document.getElementById('convAiEndpoint').value) || 'http://127.0.0.1:11434/api/generate';
    var mdl = (document.getElementById('convAiModel') && document.getElementById('convAiModel').value) || 'llama3.2';
    var lng = (document.getElementById('convAiLang') && document.getElementById('convAiLang').value) || 'Ukrainian';
    send('converterOllamaTranslate', { path: first, endpoint: ep, model: mdl, lang: lng });
  });
  var btnConvExpPreset = document.getElementById('btnConvExportPreset');
  if (btnConvExpPreset) btnConvExpPreset.addEventListener('click', function () {
    send('converterExportPreset', gatherConverterPayload(''));
  });
  var btnConvImpPreset = document.getElementById('btnConvImportPreset');
  if (btnConvImpPreset) btnConvImpPreset.addEventListener('click', function () {
    send('converterImportPreset');
  });
  var btnConvRegShell = document.getElementById('btnConvRegShell');
  if (btnConvRegShell) btnConvRegShell.addEventListener('click', function () {
    send('converterRegisterShellMenu', { enable: true });
  });
  var btnSnzUpd = document.getElementById('btnSnoozeUpdate');
  if (btnSnzUpd) btnSnzUpd.addEventListener('click', function () {
    send('snoozeUpdateLater');
    btnSnzUpd.style.display = 'none';
    var bs = document.getElementById('btnSkipUpdate');
    if (bs) bs.style.display = 'none';
  });
  var btnSkpUpd = document.getElementById('btnSkipUpdate');
  if (btnSkpUpd) btnSkpUpd.addEventListener('click', function () {
    if (window.__pendingUpdateVer) send('skipUpdateVersion', { version: window.__pendingUpdateVer });
    btnSkpUpd.style.display = 'none';
    if (btnSnzUpd) btnSnzUpd.style.display = 'none';
  });
  document.querySelectorAll('.conv-dom-pill').forEach(function (btn) {
    btn.addEventListener('click', function () {
      var dm = btn.getAttribute('data-domain');
      if (!dm) return;
      var nowActive = !btn.classList.contains('active');
      btn.classList.toggle('active', nowActive);
      btn.style.opacity = nowActive ? '1' : '0.42';
      send('converterToggleDomain', { domain: dm });
    });
  });
  var btnConvScan = document.getElementById('btnConvScanEngines');
  if (btnConvScan) btnConvScan.addEventListener('click', function () { send('converterScanEngines'); showToast('Engines rescanned'); });
  var btnConvClearF = document.getElementById('btnConvClearFiles');
  if (btnConvClearF) btnConvClearF.addEventListener('click', function () { renderConverterInspected([], []); });
  var btnConvClearD = document.getElementById('btnConvClearDone');
  if (btnConvClearD) btnConvClearD.addEventListener('click', function () { send('converterClearDone'); });
  var convQualEl = document.getElementById('convQuality');
  if (convQualEl) convQualEl.addEventListener('input', function () {
    var v = document.getElementById('convQualVal');
    if (v) v.textContent = convQualEl.value + '%';
  });
  var btnConvRun = document.getElementById('btnConvRun');
  if (btnConvRun) btnConvRun.addEventListener('click', function () {
    if (convSelectedFiles.length === 0 || !convChosenTarget) return;
    send('converterStart', gatherConverterPayload(''));
  });
  var btnConvPdf = document.getElementById('btnConvMergePdf');
  if (btnConvPdf) btnConvPdf.addEventListener('click', function () {
    if (convSelectedFiles.length === 0) return;
    send('converterStart', gatherConverterPayload('merge_pdf'));
  });
  var btnConvZip = document.getElementById('btnConvMergeZip');
  if (btnConvZip) btnConvZip.addEventListener('click', function () {
    if (convSelectedFiles.length === 0) return;
    send('converterStart', gatherConverterPayload('merge_zip'));
  });

  // === CURSOR WORKSHOP (BUILT-IN + ONLINE DIRECT INSTALL) ===
  var cursorsLoadedOnce = false;
  function renderLocalCursors(packs, activeId, cursorSize) {
    var szSel = document.getElementById('cursorSizeSelect');
    if (szSel && cursorSize) szSel.value = String(cursorSize);
    var grid = document.getElementById('cursorLocalGrid');
    if (!grid) return;
    var localCurFrag = document.createDocumentFragment();
    packs.forEach(function (p) {
      var card = document.createElement('div');
      card.className = 'cursor-card' + (p.IsActive ? ' active' : '');
      var previewHtml = p.PreviewUrl
        ? ('<img src="' + escapeHtml(p.PreviewUrl) + '" loading="lazy" />')
        : ('<svg width="34" height="34" viewBox="0 0 24 24" fill="' + escapeHtml(p.AccentHex || '#38bdf8') + '" stroke="#f8fafc" stroke-width="1.6"><path d="M4 2l7.2 18 2.6-6.6L20.5 11 4 2z"/></svg>');
      var delBtn = p.Source === 'installed'
        ? '<button type="button" class="btn btn-ghost cur-del-btn" style="padding:5px 9px; font-size:11px;">✕</button>'
        : '';
      card.innerHTML =
        '<div class="cursor-preview-box">' + previewHtml + '</div>' +
        '<div class="cursor-card-title">' + escapeHtml(p.Name || p.Id) + '</div>' +
        '<div class="cursor-card-meta"><span>' + escapeHtml(p.Source === 'builtin' ? 'Built-in HD' : (p.Author || 'Installed')) + '</span><span>' + (p.CursorCount || 1) + ' cur</span></div>' +
        '<div class="cursor-card-actions">' +
          '<button type="button" class="btn ' + (p.IsActive ? 'btn-ghost' : 'btn-primary') + ' cur-apply-btn" style="flex:1; padding:5px 10px; font-size:11.5px;">' + (p.IsActive ? '✓ Активен' : 'Применить') + '</button>' +
          delBtn +
        '</div>';
      var ab = card.querySelector('.cur-apply-btn');
      if (ab) ab.addEventListener('click', function () {
        grid.querySelectorAll('.cursor-card').forEach(function (cEl) {
          cEl.classList.remove('active');
          var bEl = cEl.querySelector('.cur-apply-btn');
          if (bEl) { bEl.classList.remove('btn-ghost'); bEl.classList.add('btn-primary'); bEl.textContent = 'Применить'; }
        });
        card.classList.add('active');
        ab.classList.remove('btn-primary');
        ab.classList.add('btn-ghost');
        ab.textContent = '✓ Активен';
        send('cursorsApplyLocal', { id: p.Id });
      });
      var db = card.querySelector('.cur-del-btn');
      if (db) db.addEventListener('click', function () { send('cursorsDeletePack', { id: p.Id }); });
      localCurFrag.appendChild(card);
    });
    grid.innerHTML = '';
    grid.appendChild(localCurFrag);
  }

  function renderOnlineCursors(packs, query) {
    var st = document.getElementById('cursorOnlineStatus');
    var grid = document.getElementById('cursorOnlineGrid');
    if (!grid) return;
    if (st) st.textContent = packs.length > 0
      ? ('Найдено наборов: ' + packs.length + (query ? (' · Запрос: «' + query + '»') : ' · Популярные'))
      : 'Ничего не найдено. Попробуйте другой запрос (например: neon, macos, dark).';
    var onlineCurFrag = document.createDocumentFragment();
    packs.forEach(function (p) {
      var card = document.createElement('div');
      card.className = 'cursor-card' + (p.IsActive ? ' active' : '');
      card.innerHTML =
        '<div class="cursor-preview-box"><img src="' + escapeHtml(p.PreviewUrl || '') + '" loading="lazy" /></div>' +
        '<div class="cursor-card-title" title="' + escapeHtml(p.Name) + '">' + escapeHtml(p.Name) + '</div>' +
        '<div class="cursor-card-meta"><span>ONLINE PACK</span><span>ZIP · .CUR/.ANI</span></div>' +
        '<div class="cursor-card-actions">' +
          '<button type="button" class="btn btn-primary cur-dl-btn" style="flex:1; padding:6px 10px; font-size:11.5px;">↓ Скачать и применить</button>' +
        '</div>';
      var dlb = card.querySelector('.cur-dl-btn');
      if (dlb) dlb.addEventListener('click', function () {
        dlb.disabled = true;
        dlb.textContent = '⏳ Загрузка...';
        send('cursorsDownloadApply', { id: p.Id, name: p.Name, previewUrl: p.PreviewUrl, downloadUrl: p.DownloadUrl });
        setTimeout(function () { dlb.disabled = false; dlb.textContent = '✓ Установлен'; }, 2600);
      });
      onlineCurFrag.appendChild(card);
    });
    grid.innerHTML = '';
    grid.appendChild(onlineCurFrag);
  }

  function triggerCursorSearch(q) {
    var st = document.getElementById('cursorOnlineStatus');
    if (st) st.textContent = '⏳ Загрузка каталога курсоров...';
    send('cursorsSearchOnline', { query: q || '', page: 0 });
  }

  var navCurBtn = document.querySelector('.nav-item[data-tab="cursors"]');
  if (navCurBtn) {
    navCurBtn.addEventListener('click', function () {
      send('cursorsGetInstalled');
      if (!cursorsLoadedOnce) {
        cursorsLoadedOnce = true;
        triggerCursorSearch('');
      }
    });
  }
  var btnCurSearch = document.getElementById('btnCursorSearch');
  var curSearchInp = document.getElementById('cursorSearchInput');
  if (btnCurSearch) btnCurSearch.addEventListener('click', function () { triggerCursorSearch(curSearchInp ? curSearchInp.value : ''); });
  if (curSearchInp) curSearchInp.addEventListener('keydown', function (ev) { if (ev.key === 'Enter') triggerCursorSearch(curSearchInp.value); });
  document.querySelectorAll('.cur-tag-btn').forEach(function (btn) {
    btn.addEventListener('click', function () {
      document.querySelectorAll('.cur-tag-btn').forEach(function (b) { b.classList.remove('active'); });
      btn.classList.add('active');
      var q = btn.getAttribute('data-q') || '';
      if (curSearchInp) curSearchInp.value = q;
      triggerCursorSearch(q);
    });
  });
  var btnCurImp = document.getElementById('btnCursorImport');
  if (btnCurImp) btnCurImp.addEventListener('click', function () { send('cursorsImportLocal'); });
  var btnCurReset = document.getElementById('btnCursorReset');
  if (btnCurReset) btnCurReset.addEventListener('click', function () { send('cursorsResetDefault'); });
  var curSzSel = document.getElementById('cursorSizeSelect');
  if (curSzSel) curSzSel.addEventListener('change', function () { send('cursorsSetSize', { size: parseInt(curSzSel.value, 10) || 32 }); });

  // === VOLUNTARY SUPPORT / DONATE MODAL (Donatello) ===
  var DONATE_URL = 'https://share.google/EtGgv57HnqbqXptAz';
  var donateModal = document.getElementById('donateModal');
  var btnOpenDonate = document.getElementById('btnOpenDonate');
  var btnDonateClose = document.getElementById('btnDonateClose');
  var btnDonateDonatello = document.getElementById('btnDonateDonatello');
  if (btnOpenDonate && donateModal) {
    btnOpenDonate.addEventListener('click', function () {
      donateModal.style.display = 'flex';
    });
    donateModal.addEventListener('click', function (ev) {
      if (ev.target === donateModal) donateModal.style.display = 'none';
    });
  }
  if (btnDonateClose && donateModal) {
    btnDonateClose.addEventListener('click', function () { donateModal.style.display = 'none'; });
  }
  if (btnDonateDonatello) {
    btnDonateDonatello.addEventListener('click', function () {
      send('openExternalUrl', { url: DONATE_URL });
      if (donateModal) donateModal.style.display = 'none';
      showToast('♥ Thank you for supporting AuraWall!');
    });
  }

  send('getState');
})();
