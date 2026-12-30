# AFTER · Аудит локалізації

Гілка `localization` · стан коду `5d490db63` · база `dev` на `0505faa9b`.

**232 входження текстів і шаблонів для гравця в 25 файлах C#**. Це 204 різні значення на 197 рядках коду. Один рядок може містити обидва варіанти умовного виразу. Однаковий текст у різних місцях може потребувати різних перекладів. Список відображає можливі стани за кодом, без підтвердження кожного стану у Play Mode.

## Рішення до перенесення текстів

1. **Будівлі.** У `BuildingInfoPopup.cs` на рядках 49–51 тип ефекту залежить від англійських значень Production, Storage та суфікса /m. У `UpgradeBuildingPopup.cs` на рядках 49 і 58 суфікс видаляється. Рекомендовано передавати тип ефекту, число й одиницю окремо. Переклад має впливати тільки на показ.
2. **Журнал.** У `DialogueSelector.cs` на рядках 39, 62–63 і 82 використано першу мову та обов’язкову повноту всіх мов. Просте додавання uk до неповного каталогу може виключити персонажів і репліки з вибору. У `DialogueProgress.cs` на рядку 223 перший показ залежить від рівності текстів. Рекомендовано зберегти поточну логіку вибору й перевірки оригіналу, а переклад отримувати за ID під час показу. Окремо перевірити старі збереження й зміну мови між отриманням та читанням.
3. **Назви й граматика.** Райони, ресурси та події виводяться з enum. Потрібен явний зв’язок ID з ключем. Складені фрази на кшталт Upgrade + назва мають стати цілісними шаблонами. У навчанні зберегти параметри {cost}, {building}, розмітку й поділ заголовка та опису.
4. **Числа і час.** Окремо погодити скорочення K/M/B/T/Q/G, Lv., одиниці швидкості, роздільники та множину. Не змінювати числові значення, ID подій і формат збережень.
5. **Шрифт.** У таблицях символів 12 файлів Orbitron і Rajdhani немає українських літер. Списки резервних шрифтів у відповідних TMP-ресурсах і TMP Settings порожні. Потрібно підібрати шрифт і перевірити його в грі.

## Межі аудиту

- Перевірено 249 файлів C# в Assets/Scripts, скрипти сцен і пов’язані компоненти навчання. Зіставлено рядкові літерали та інтерполяції для конфігурацій редактора й Android, присвоєння тексту, ToString та умови показу. Технічні імена об’єктів, діагностику, шляхи, ключі збережень та інтерфейс редактора не включено до списку перекладів.
- Перевірено 5 увімкнених сцен і 2 693 префаби в Assets/Scripts, Assets/AssetDataBase та Assets/Scenes без Approved і InProgress. Виявлено 146 текстових написів і 40 числових або символьних значень. Частина написів замінюється програмно.
- У даних гри 121 поле для перевірки, включно з 21 кроком навчання, 30 полями протоколу та 18 іменами й ролями. Каталог містить 1 380 основних реплік, а Restoration/Story.json містить ще 10. Копію для виконання звірено з авторським каталогом за ID та значенням без подвійного підрахунку.
- На мініатюрах 106 зображень Assets/Source/UI явних текстових написів інтерфейсу не виявлено. Дрібні елементи, сторонні матеріали та написи в 3D-світі потребують окремого огляду в грі.
- Категорії відображають різні властивості коду й можуть стосуватися одного рядка. Їх не слід підсумовувати як кількість ключів. Тексти з префабів та каталоги залишаються у своїх вихідних файлах.

## Реєстр C#

У колонці «Місце» після імені файлу наведено рядок, за наявності також колонку. Для умовних виразів кожний варіант показано окремо. Зворотна скісна риска з n означає перенос рядка.

## Текст у коді · 232

### Баланс і ресурси

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>Missing input</code> | [ResourceBalancePopup.cs:108:42](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceBalancePopup.cs#L108)<br>Label | Виробництво зупинилося через брак сировини. |
| <code>Input shortage</code> | [ResourceBalancePopup.cs:108:60](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceBalancePopup.cs#L108)<br>Label | Нестача сировини обмежує продуктивність. |
| <code>Storage full</code> | [ResourceBalancePopup.cs:109:44](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceBalancePopup.cs#L109)<br>Label | Виробництво зупинилося, склад заповнено. |
| <code>Storage limited</code> | [ResourceBalancePopup.cs:109:61](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceBalancePopup.cs#L109)<br>Label | Недостатня місткість обмежує продуктивність. |
| <code>Running</code> | [ResourceBalancePopup.cs:110:18](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceBalancePopup.cs#L110)<br>Label | Виробництво без обмежень. Ці статуси використовує також картка будівлі. |
| <code>$&quot;{DataUtility.ValueToString(model.CurrentProduction)} / min&quot;</code> | [ResourceInfoPopup.cs:34:42](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceInfoPopup.cs#L34)<br>Show | Поточне виробництво за хвилину. |
| <code>$&quot;{DataUtility.ValueToString(model.CurrentUse)} / min&quot;</code> | [ResourceInfoPopup.cs:42:39](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceInfoPopup.cs#L42)<br>Show | Поточне споживання за хвилину. |

### Будівлі

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>This will free the building plot.</code> | [ConfirmDismantlePopup.cs:35:27](../X-Idle/Assets/Scripts/UI/Popup/Confirmation/ConfirmDismantlePopup.cs#L35)<br>RefreshDescription | Підтвердження звільнення ділянки при демонтажі. |
| <code>\nResources lost on dismantle\n</code> | [ConfirmDismantlePopup.cs:40:28](../X-Idle/Assets/Scripts/UI/Popup/Confirmation/ConfirmDismantlePopup.cs#L40)<br>RefreshDescription | Якщо зниження місткості призведе до втрати ресурсів, перед їх переліком. |
| <code>$&quot;Lv. {model.BuildingModel.Level}&quot;</code> | [ConfirmDismantlePopup.cs:56:32](../X-Idle/Assets/Scripts/UI/Popup/Confirmation/ConfirmDismantlePopup.cs#L56)<br>Show | Рівень споруди, яку збираються демонтувати. |
| <code>$&quot;{building.Name} Lv. {building.RequireLevel} required&quot;</code> | [CreateBuildingPopup.cs:153:32](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L153)<br>GetUnavailableReason | Немає потрібної будівлі чи її рівень замалий для будівництва. |
| <code>$&quot;Need {FormatCost(resource.RequireAmount - resource.Count)} more {resource.Name}&quot;</code> | [CreateBuildingPopup.cs:158:32](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L158)<br>GetUnavailableReason | Не вистачає ресурсу на будівництво, показано різницю. |
| <code>Construction cost unavailable</code> | [CreateBuildingPopup.cs:162:24](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L162)<br>GetUnavailableReason | Вартість будівництва не визначено. |
| <code>Construction unavailable</code> | [CreateBuildingPopup.cs:165:60](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L165)<br>GetUnavailableReason | Будівництво неможливе з іншої причини. |
| <code>$&quot;Lv. {building.RequireLevel}&quot;</code> | [CreateBuildingPopup.cs:175:81](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L175)<br>ShowRequirements | Потрібний рівень споруди у вимогах. |
| <code>Cost</code> | [CreateBuildingPopup.cs:184:81](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L184)<br>ShowRequirements | Підпис рядка ціни ресурсу. |
| <code>Cost</code> | [CreateBuildingPopup.cs:189:38](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L189)<br>ShowRequirements | Підпис рядка ціни без оплати. |
| <code>Free</code> | [CreateBuildingPopup.cs:189:46](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L189)<br>ShowRequirements | За правилами будівництво безкоштовне. |
| <code>Build time</code> | [CreateBuildingPopup.cs:191:49](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L191)<br>ShowRequirements | Тривалість нового будівництва. |
| <code>$&quot;Lv. {model.Level}&quot;</code> | [BuildingInfoPopup.cs:47:32](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L47)<br>Show | Рівень у картці споруди. |
| <code>$&quot;Produces {primaryEffect.Text}&quot;</code> | [BuildingInfoPopup.cs:55:42](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L55)<br>Show | Перший ефект — виробництво ресурсу за хвилину. |
| <code>Increases production</code> | [BuildingInfoPopup.cs:60:42](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L60)<br>Show | Перший ефект — бонус виробництва. |
| <code>Increases storage capacity</code> | [BuildingInfoPopup.cs:65:42](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L65)<br>Show | Перший ефект — бонус місткості. |
| <code> / min</code> | [BuildingInfoPopup.cs:90:54](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L90)<br>Show | Заміна внутрішнього суфікса швидкості на одиницю для гравця. |
| <code>Production</code> | [BuildingInfoPopup.cs:91:51](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L91)<br>Show | Підпис основного виробництва. |
| <code>Production bonus</code> | [BuildingInfoPopup.cs:91:86](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L91)<br>Show | Підпис бонусу виробництва. |
| <code>Storage bonus</code> | [BuildingInfoPopup.cs:91:124](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L91)<br>Show | Підпис бонусу місткості. |
| <code>City Core</code> | [BuildingListPopup.cs:70:42](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingListPopup.cs#L70)<br>AddBuilding | Центральний район у рядку будівлі та підтвердженні переходу. |
| <code>Old Town</code> | [BuildingListPopup.cs:71:41](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingListPopup.cs#L71)<br>AddBuilding | Старе місто у рядку будівлі та підтвердженні переходу. |
| <code>$&quot;{template.Name}\n&lt;size=85%&gt;Lv. {building.Level}   {district}&lt;/size&gt;&quot;</code> | [BuildingListPopup.cs:75:60](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingListPopup.cs#L75)<br>AddBuilding | Розгорнутий баланс показує назву, рівень і район. |
| <code>$&quot;Lv. {building.Level}    {district}   ›&quot;</code> | [BuildingListPopup.cs:76:44](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingListPopup.cs#L76)<br>AddBuilding | Перелік будівель без показників, рівень і район. |
| <code>$&quot;Lv. {building.Level}&quot;</code> | [GoToBuildingPopup.cs:37:28](../X-Idle/Assets/Scripts/UI/Popup/Info/GoToBuildingPopup.cs#L37)<br>Show | Рівень у підтвердженні переходу до споруди. |
| <code>$&quot;Lv. {model.BuildingModel.Level}&quot;</code> | [SelectBuildingPopup.cs:33:32](../X-Idle/Assets/Scripts/UI/Popup/Select/SelectBuildingPopup.cs#L33)<br>Show | Рівень вибраної будівлі. |
| <code>$&quot;Lv. {model.Level} → Lv. {model.Level + 1}&quot;</code> | [UpgradeBuildingPopup.cs:43:29](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L43)<br>Show | Зміна рівня при покращенні. |
| <code>Production bonus</code> | [UpgradeBuildingPopup.cs:47:52](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L47)<br>Show | Бонус виробництва під час покращення штабу. |
| <code>$&quot;{output.ResourceName} / min&quot;</code> | [UpgradeBuildingPopup.cs:47:73](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L47)<br>Show | Звичайний обсяг продукції за хвилину. |
| <code>Storage bonus</code> | [UpgradeBuildingPopup.cs:53:42](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L53)<br>Show | Зміна бонусу місткості. |
| <code>Storage</code> | [UpgradeBuildingPopup.cs:53:60](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L53)<br>Show | Зміна місткості сховища. |
| <code>$&quot;{use.ResourceName} use / min&quot;</code> | [UpgradeBuildingPopup.cs:57:46](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L57)<br>Show | Витрата вхідного ресурсу за хвилину при покращенні. |
| <code>$&quot;Lv. {building.RequireLevel}&quot;</code> | [UpgradeBuildingPopup.cs:65:89](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L65)<br>Show | Умови покращення, необхідний рівень іншої споруди. |
| <code>$&quot;{building.Name} Lv. {building.RequireLevel} required&quot;</code> | [UpgradeBuildingPopup.cs:67:36](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L67)<br>Show | Не вистачає рівня потрібної будівлі. |
| <code>$&quot;Need {DataUtility.ValueToString(resource.RequireAmount - resource.Count)} more {resource.Name}&quot;</code> | [UpgradeBuildingPopup.cs:77:36](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L77)<br>Show | Бракує ресурсу для підвищення рівня. |
| <code>Upgrade time</code> | [UpgradeBuildingPopup.cs:80:59](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L80)<br>Show | Час покращення будівлі. |
| <code>Requirements not met</code> | [UpgradeBuildingPopup.cs:84:39](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L84)<br>Show | Не виконано вимоги до покращення, іншої причини немає. |

### Ділянки

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>CLEAR RUBBLE</code> | [LockedPlaceholderPopup.cs:41:37](../X-Idle/Assets/Scripts/UI/Popup/Locked/LockedPlaceholderPopup.cs#L41)<br>Show | Ділянка із завалами. |
| <code>PLOT LOCKED</code> | [LockedPlaceholderPopup.cs:41:54](../X-Idle/Assets/Scripts/UI/Popup/Locked/LockedPlaceholderPopup.cs#L41)<br>Show | Заблокована ділянка без завалів. |
| <code>$&quot;Lv. {building.Level} / {building.RequireLevel}&quot;</code> | [LockedPlaceholderPopup.cs:49:76](../X-Idle/Assets/Scripts/UI/Popup/Locked/LockedPlaceholderPopup.cs#L49)<br>Show | Поточний і потрібний рівень споруди для доступу. |
| <code>$&quot;{building.Name} Lv. {building.RequireLevel} required&quot;</code> | [LockedPlaceholderPopup.cs:51:45](../X-Idle/Assets/Scripts/UI/Popup/Locked/LockedPlaceholderPopup.cs#L51)<br>Show | Для розчищення бракує потрібного рівня. |
| <code>$&quot;Upgrade the {building.Name} to unlock this plot.&quot;</code> | [LockedPlaceholderPopup.cs:52:29](../X-Idle/Assets/Scripts/UI/Popup/Locked/LockedPlaceholderPopup.cs#L52)<br>Show | Щоб відкрити ділянку, потрібно покращити будівлю. |
| <code>$&quot;Need {DataUtility.ValueToString(resource.RequireAmount - resource.Count)} more {resource.Name}&quot;</code> | [LockedPlaceholderPopup.cs:60:36](../X-Idle/Assets/Scripts/UI/Popup/Locked/LockedPlaceholderPopup.cs#L60)<br>Show | Не вистачає ресурсу на розчищення, показано дефіцит. |
| <code>Clear rubble</code> | [LockedPlaceholderPopup.cs:63:77](../X-Idle/Assets/Scripts/UI/Popup/Locked/LockedPlaceholderPopup.cs#L63)<br>Show | Дія для ділянки із завалами. |
| <code>Unlock</code> | [LockedPlaceholderPopup.cs:63:94](../X-Idle/Assets/Scripts/UI/Popup/Locked/LockedPlaceholderPopup.cs#L63)<br>Show | Дія відкриття іншої заблокованої ділянки. |
| <code>Requirements not met</code> | [LockedPlaceholderPopup.cs:66:39](../X-Idle/Assets/Scripts/UI/Popup/Locked/LockedPlaceholderPopup.cs#L66)<br>Show | Дія недоступна без конкретнішого пояснення. |

### Журнал та архів

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>Restoration 05  /  First Signal</code> | [RestorationStory.cs:25:25](../X-Idle/Assets/Scripts/Data/Narrative/RestorationStory.cs#L25)<br>Context | Контекст сюжетної репліки після п’ятої цілі. |
| <code>Restoration 10  /  City restored</code> | [RestorationStory.cs:26:25](../X-Idle/Assets/Scripts/Data/Narrative/RestorationStory.cs#L26)<br>Context | Контекст фінальної репліки після десятої цілі. |
| <code>Restoration </code> | [RestorationStory.cs:27:22](../X-Idle/Assets/Scripts/Data/Narrative/RestorationStory.cs#L27)<br>Context | Префікс для інших етапів відновлення, дописується номер. |
| <code>Archive</code> | [JournalPopup.cs:79:51](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L79)<br>Build | Кнопка архіву під час створення панелі. |
| <code>Prev</code> | [JournalPopup.cs:92:49](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L92)<br>Build | Перехід на попередню сторінку. |
| <code>Next</code> | [JournalPopup.cs:93:45](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L93)<br>Build | Перехід на наступну сторінку. |
| <code>Back to journal</code> | [JournalPopup.cs:107:47](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L107)<br>Build | Початковий підпис повернення з повідомлення. |
| <code>CITY ARCHIVE</code> | [JournalPopup.cs:125:46](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L125)<br>ShowList | Заголовок архіву в списку або деталях. |
| <code>JOURNAL</code> | [JournalPopup.cs:125:63](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L125)<br>ShowList | Заголовок журналу в списку або деталях. |
| <code>Journal</code> | [JournalPopup.cs:127:79](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L127)<br>ShowList | Перехід з архіву до журналу. |
| <code>Archive</code> | [JournalPopup.cs:127:91](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L127)<br>ShowList | Перехід з журналу до архіву. |
| <code>All speakers</code> | [JournalPopup.cs:136:30](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L136)<br>ShowList | Фільтр без обмеження за персонажем у списку чи виборі автора. |
| <code>$&quot;Unread ({unread})&quot;</code> | [JournalPopup.cs:157:64](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L157)<br>ShowList | Кількість непрочитаних повідомлень у фільтрі. |
| <code>1 message</code> | [JournalPopup.cs:168:41](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L168)<br>ShowList | На єдиній сторінці відображається одне повідомлення. |
| <code>$&quot;{m_filtered.Count} messages&quot;</code> | [JournalPopup.cs:168:55](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L168)<br>ShowList | Нуль або кілька повідомлень, потрібні правила множини. Лише коли список займає до однієї сторінки. |
| <code>No unread messages.</code> | [JournalPopup.cs:170:43](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L170)<br>ShowList | Фільтр непрочитаних повернув порожній список. |
| <code>Messages from your city will appear here.</code> | [JournalPopup.cs:170:67](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L170)<br>ShowList | У журналі ще немає повідомлень. |
| <code>SPEAKERS</code> | [JournalPopup.cs:180:36](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L180)<br>OpenSpeakers | Вибір персонажа для фільтра. |
| <code>All speakers</code> | [JournalPopup.cs:201:26](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L201)<br>OpenSpeakers | Фільтр без обмеження за персонажем у списку чи виборі автора. |
| <code>Back to journal</code> | [JournalPopup.cs:206:40](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L206)<br>OpenSpeakers | Повернення з вибору персонажа. |
| <code>CITY ARCHIVE</code> | [JournalPopup.cs:211:48](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L211)<br>OpenEntry | Заголовок архіву в списку або деталях. |
| <code>JOURNAL</code> | [JournalPopup.cs:211:65](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L211)<br>OpenEntry | Заголовок журналу в списку або деталях. |
| <code>Back to archive</code> | [JournalPopup.cs:212:76](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L212)<br>OpenEntry | Повернення з повідомлення до архіву. |
| <code>Back to journal</code> | [JournalPopup.cs:212:96](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L212)<br>OpenEntry | Повернення з повідомлення до журналу. |
| <code>HQ introduction</code> | [JournalPopup.cs:229:35](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L229)<br>Context | Контекст першого знайомства зі штабом. |
| <code> Lv. </code> | [JournalPopup.cs:231:46](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L231)<br>Context | Суфікс рівня будівлі, якщо він більший за один. |
| <code>Rubble cleared</code> | [JournalPopup.cs:234:53](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L234)<br>Context | Контекст повідомлення про розчищення завалу. |
| <code>Story</code> | [JournalPopup.cs:235:25](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L235)<br>Context | Повідомлення без визначеного типу події. |

### Звіт за час відсутності

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>No resources gained</code> | [OfflineRewardPopup.cs:57:48](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L57)<br>Populate | За час відсутності немає отриманих ресурсів. |
| <code>CITY WORK</code> | [OfflineRewardPopup.cs:82:95](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L82)<br>PopulateWork | Заголовок блоку робіт у звіті за час відсутності. |
| <code>$&quot;Restoration\n&lt;size=80%&gt;{title}&lt;/size&gt;&quot;</code> | [OfflineRewardPopup.cs:95:21](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L95)<br>PopulateWork | Відновлення завершило ціль за час відсутності. |
| <code>Complete</code> | [OfflineRewardPopup.cs:95:63](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L95)<br>PopulateWork | Статус виконаної цілі. |
| <code>Upgraded</code> | [OfflineRewardPopup.cs:99:52](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L99)<br>PopulateWork | Завершилося покращення. |
| <code>Cleared</code> | [OfflineRewardPopup.cs:100:56](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L100)<br>PopulateWork | Завершилось розчищення. |
| <code>Built</code> | [OfflineRewardPopup.cs:101:26](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L101)<br>PopulateWork | Завершилось будівництво. |
| <code>Started</code> | [OfflineRewardPopup.cs:104:30](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L104)<br>PopulateWork | Бригада почала роботу за час відсутності. |

### Карта та райони

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>$&quot;Lv. {headquarters.Level}&quot;</code> | [CityInfoPopup.cs:51:69](../X-Idle/Assets/Scripts/UI/Popup/Info/CityInfoPopup.cs#L51)<br>Show | Поточний рівень штабу в інформації про місто. |
| <code>Available   ›</code> | [CityInfoPopup.cs:61:56](../X-Idle/Assets/Scripts/UI/Popup/Info/CityInfoPopup.cs#L61)<br>Show | Район відкритий для входу. |
| <code>Locked</code> | [CityInfoPopup.cs:62:68](../X-Idle/Assets/Scripts/UI/Popup/Info/CityInfoPopup.cs#L62)<br>Show | Ironworks ще закритий. |
| <code>Unavailable</code> | [CityInfoPopup.cs:62:79](../X-Idle/Assets/Scripts/UI/Popup/Info/CityInfoPopup.cs#L62)<br>Show | Район недоступний або не знайдено його даних. |
| <code>HQ Lv. 3 required</code> | [CityInfoPopup.cs:65:23](../X-Idle/Assets/Scripts/UI/Popup/Info/CityInfoPopup.cs#L65)<br>Show | Пояснення блокування Ironworks до рівня штабу 3. |
| <code>City Core</code> | [DistrictInfoPopup.cs:41:52](../X-Idle/Assets/Scripts/UI/Popup/Info/DistrictInfoPopup.cs#L41)<br>Show | Назва центрального району в картці на мапі. |
| <code>Old Town</code> | [DistrictInfoPopup.cs:42:51](../X-Idle/Assets/Scripts/UI/Popup/Info/DistrictInfoPopup.cs#L42)<br>Show | Назва старого міста в картці на мапі. |
| <code>District Available</code> | [DistrictInfoPopup.cs:45:50](../X-Idle/Assets/Scripts/UI/Popup/Info/DistrictInfoPopup.cs#L45)<br>Show | У район можна увійти. |
| <code>District Locked</code> | [DistrictInfoPopup.cs:46:52](../X-Idle/Assets/Scripts/UI/Popup/Info/DistrictInfoPopup.cs#L46)<br>Show | Заблокований Ironworks. |
| <code>District Unavailable</code> | [DistrictInfoPopup.cs:46:72](../X-Idle/Assets/Scripts/UI/Popup/Info/DistrictInfoPopup.cs#L46)<br>Show | Вхід до іншого району недоступний. |
| <code>Enter district</code> | [UISystem.cs:253:36](../X-Idle/Assets/Scripts/UI/UISystem.cs#L253)<br>OpenDistrictInfoEventHandler | Дія входу до доступного району. |
| <code>CITY CORE HQ LV. 3 REQUIRED</code> | [UISystem.cs:254:19](../X-Idle/Assets/Scripts/UI/UISystem.cs#L254)<br>OpenDistrictInfoEventHandler | Кнопка входу в Ironworks, якщо штаб нижче рівня 3. |
| <code>DISTRICT UNAVAILABLE</code> | [UISystem.cs:255:19](../X-Idle/Assets/Scripts/UI/UISystem.cs#L255)<br>OpenDistrictInfoEventHandler | Інший недоступний район. |

### Меню

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>Balance</code> | [MenuElementController.cs:27:53](../X-Idle/Assets/Scripts/UI/Controller/MenuElementController.cs#L27)<br>CreateBalanceItem | Програмно доданий пункт балансу. |
| <code>Buildings</code> | [MenuElementController.cs:30:47](../X-Idle/Assets/Scripts/UI/Controller/MenuElementController.cs#L30)<br>CreateBuildingsItem | Програмно доданий пункт списку будівель. |

### Навчання

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>Menu  ›  &lt;color=#FFBF4A&gt;Buildings&lt;/color&gt;\nGo to any building in any district.</code> | [CityTutorial.cs:31:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L31)<br>BuildingsHint | Підказка переходу до списку споруд будь-якого району. |
| <code>Menu  ›  &lt;color=#FFBF4A&gt;Balance&lt;/color&gt;\nCompare production and consumption.</code> | [CityTutorial.cs:33:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L33)<br>BalanceHint | Підказка про порівняння виробництва й витрат у меню. |
| <code>&lt;color=#FFBF4A&gt;Work timers&lt;/color&gt;\nEach crew handles one job at a time.\nTap for time left. Work continues offline.</code> | [CityTutorial.cs:36:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L36)<br>TimerHint | Пояснення таймера активної бригади та роботи офлайн. |
| <code>&lt;color=#FFBF4A&gt;Second crew ready&lt;/color&gt;\nRun two jobs at once.\nBoth districts share your crews.</code> | [CityTutorial.cs:38:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L38)<br>SecondCrewHint | Відкрито другу бригаду для обох районів. |
| <code>&lt;color=#FFBF4A&gt;Third crew ready&lt;/color&gt;\nRun three jobs at once.\nBoth districts share your crews.</code> | [CityTutorial.cs:40:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L40)<br>ThirdCrewHint | Відкрито третю бригаду для обох районів. |
| <code>&lt;color=#FFBF4A&gt;Two waiting slots&lt;/color&gt;\nOrder jobs while crews are busy.\nBoth districts share the queue.</code> | [CityTutorial.cs:42:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L42)<br>QueueUnlockedHint | Розблоковано два місця очікування. |
| <code>&lt;color=#FFBF4A&gt;Work queue&lt;/color&gt;\nIf crews are busy, new jobs wait here.</code> | [CityTutorial.cs:44:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L44)<br>QueueHint | Коротка підказка черги на панелі, коли є місця. |
| <code>&lt;color=#FFBF4A&gt;Work queue&lt;/color&gt;\nCrews busy? Order a job as usual.\nA free crew starts the next ready job.</code> | [CityTutorial.cs:46:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L46)<br>QueueInstructions | Розширене пояснення автоматичного старту роботи поза панеллю. |
| <code>&lt;color=#FFBF4A&gt;Work queue&lt;/color&gt;  ·  0 slots\nWait for a free crew to start a job.</code> | [CityTutorial.cs:48:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L48)<br>NoSlotsHint | Коротка підказка, коли ще немає місць у черзі. |
| <code>\nGoal 05 unlocks two waiting slots.</code> | [CityTutorial.cs:50:35](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L50)<br>NoSlotsInstructions | Додаток до підказки поза панеллю про відкриття місць за ціль 05. |
| <code>&lt;color=#FFBF4A&gt;Job queued&lt;/color&gt;\n#1 is first. You pay when work starts.\nTap here to view or cancel jobs.</code> | [CityTutorial.cs:52:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L52)<br>QueuedHint | Замовлення додано в чергу, пояснюються оплата та порядок. |
| <code>&lt;color=#FFBF4A&gt;Waiting jobs&lt;/color&gt;\nTap Cancel, then confirm to remove a job.</code> | [CityTutorial.cs:54:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L54)<br>CancelHint | Пояснення скасування замовлення з підтвердженням. |
| <code>&lt;color=#FFBF4A&gt;Restoration Protocol&lt;/color&gt;\nTap the icon to see your next goal.</code> | [CityTutorial.cs:57:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L57)<br>ExpandProtocol | Потрібно розгорнути згорнутий віджет протоколу. |
| <code>&lt;color=#FFBF4A&gt;Restoration Protocol&lt;/color&gt;\nTap the task to see requirements and rewards.</code> | [CityTutorial.cs:59:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L59)<br>OpenProtocol | Підказка відкрити деталі завдання в розгорнутому віджеті. |
| <code>&lt;color=#FFBF4A&gt;Earn city upgrades&lt;/color&gt;\nFinish the checklist to earn this reward.</code> | [CityTutorial.cs:61:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L61)<br>ProtocolReward | У відкритому протоколі пояснюється нагорода за ціль. |
| <code>&lt;color=#FFBF4A&gt;Supplies ready&lt;/color&gt;\nOpen the Protocol to review your delivery.</code> | [CityTutorial.cs:63:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L63)<br>ProtocolReady | Є запаси для постачання, пропонується відкрити протокол. |
| <code>Tap &lt;color=#FFBF4A&gt;Review delivery&lt;/color&gt;\nCheck what you&#x27;ll send and what&#x27;s left.</code> | [CityTutorial.cs:65:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L65)<br>ReviewDelivery | Крок перегляду поставки перед підтвердженням. |
| <code>Tap &lt;color=#FFBF4A&gt;Deliver&lt;/color&gt; to confirm\nSend these supplies to earn the reward.</code> | [CityTutorial.cs:67:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L67)<br>ConfirmDelivery | Останній крок підтвердження повної поставки. |
| <code>Skip tutorial</code> | [CityTutorialOverlay.cs:143:50](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorialOverlay.cs#L143)<br>RefreshCard | Пропуск основного навчання. |
| <code>Next</code> | [CityTutorialOverlay.cs:143:80](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorialOverlay.cs#L143)<br>RefreshCard | Є наступна підказка. |
| <code>Got it</code> | [CityTutorialOverlay.cs:143:89](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorialOverlay.cs#L143)<br>RefreshCard | Закриття останньої підказки. |

### Переходи

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>Loading city…</code> | [ShowCurtainsContext.cs:13:30](../X-Idle/Assets/Scripts/UI/Event/Context/ShowCurtainsContext.cs#L13)<br>ShowCurtainsContext | Типовий напис завіси завантаження, якщо виклик не передав власне повідомлення. |
| <code>Resetting progress…</code> | [PopupManager.cs:144:96](../X-Idle/Assets/Scripts/UI/Popup/PopupManager.cs#L144)<br>ShowResetCurtain | Скидання прогресу. |
| <code>Entering City Core…</code> | [PopupManager.cs:153:42](../X-Idle/Assets/Scripts/UI/Popup/PopupManager.cs#L153)<br>ShowNavigationCurtain | Перехід до City Core. |
| <code>Loading city…</code> | [PopupManager.cs:154:25](../X-Idle/Assets/Scripts/UI/Popup/PopupManager.cs#L154)<br>ShowNavigationCurtain | Завантаження міста під час навігації. |
| <code>$&quot;Entering {district}…&quot;</code> | [PopupManager.cs:155:22](../X-Idle/Assets/Scripts/UI/Popup/PopupManager.cs#L155)<br>ShowNavigationCurtain | Вхід до іншого району, назва вставляється з enum. |

### Протокол відновлення

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>$&quot;PROTOCOL {Preview.Step:00} / {Preview.Total:00}&quot;</code> | [RestorationView.cs:50:37](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L50)<br>Protocol | Номер поточної цілі та загальна кількість на HUD і в деталях. |
| <code>$&quot;+{m.Value}% Energy production&quot;</code> | [RestorationView.cs:64:57](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L64)<br>RestorationView | Нагорода збільшує виробництво енергії. |
| <code>$&quot;+{m.Value}% storage capacity&quot;</code> | [RestorationView.cs:65:48](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L65)<br>RestorationView | Нагорода збільшує місткість сховища. |
| <code>$&quot;-{m.Value}% Water used in recipes&quot;</code> | [RestorationView.cs:66:58](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L66)<br>RestorationView | Нагорода зменшує витрати води в рецептах. |
| <code>$&quot;+{m.Value} h offline production&quot;</code> | [RestorationView.cs:67:51](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L67)<br>RestorationView | Нагорода подовжує час офлайн-виробництва. |
| <code>$&quot;-{m.Value}% new building cost&quot;</code> | [RestorationView.cs:68:60](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L68)<br>RestorationView | Знижка на нові споруди за виконання цілі. |
| <code>$&quot;+{m.Value}% production&quot;</code> | [RestorationView.cs:69:22](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L69)<br>RestorationView | Загальний бонус виробництва в описі нагороди. |
| <code>$&quot;{u.Value} shared crews&quot;</code> | [RestorationView.cs:73:44](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L73)<br>RestorationView | Розблокування спільних бригад. Потрібна множина. |
| <code>$&quot;{u.Value} shared waiting slots&quot;</code> | [RestorationView.cs:74:49](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L74)<br>RestorationView | Розблокування місць у спільній черзі. |
| <code>Restored HQ</code> | [RestorationView.cs:75:52](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L75)<br>RestorationView | Нагорода за відновлення штабу. |
| <code>Archive</code> | [RestorationView.cs:76:22](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L76)<br>RestorationView | Підпис нагороди для решти типів розблокування (архів). |
| <code>$&quot;{template.Name}  Lv. {b.RequiredLevel}+&quot;</code> | [RestorationView.cs:86:41](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L86)<br>RestorationView | Потрібно кілька споруд заданого рівня або вище. |
| <code>Lv. </code> | [RestorationView.cs:87:58](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L87)<br>RestorationView | Префікс рівня для цілі на одну споруду. |
| <code>Open</code> | [RestorationView.cs:99:77](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L99)<br>RestorationView | Доступ до району вже відкрито. |
| <code>Locked</code> | [RestorationView.cs:99:86](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L99)<br>RestorationView | Для виконання цілі потрібно відкрити район. |
| <code>$&quot;{produced.Resource} produced&quot;</code> | [RestorationView.cs:116:37](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L116)<br>RestorationView | Умова цілі за загальним обсягом виробництва ресурсу. |
| <code>$&quot; (+{line.Reserve} reserve)&quot;</code> | [RestorationView.cs:123:68](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L123)<br>RestorationView | Залишок, який не можна витратити під час постачання. |
| <code>Deliver supplies</code> | [RestorationView.cs:134:51](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L134)<br>RestorationView | Вистачає на повну поставку. |
| <code>Contribute supplies</code> | [RestorationView.cs:134:72](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L134)<br>RestorationView | Доступний лише частковий внесок. |
| <code>Review delivery</code> | [RestorationView.cs:135:26](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L135)<br>RestorationView | Вимоги виконано й доступна повна або часткова поставка. Гравець може переглянути суму до відправлення. |
| <code>Check the amounts before sending.</code> | [RestorationView.cs:136:24](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L136)<br>RestorationView | Вимоги виконано й доступна повна або часткова поставка. Гравець може переглянути суму до відправлення. |
| <code>Ready</code> | [RestorationView.cs:137:25](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L137)<br>RestorationView | Вимоги виконано й доступна повна або часткова поставка. Гравець може переглянути суму до відправлення. |
| <code>Saving progress</code> | [RestorationView.cs:142:22](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L142)<br>RestorationView | Запасний підпис HUD, коли немає активного завдання. |
| <code>Done</code> | [RestorationView.cs:143:40](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L143)<br>RestorationView | Ціль готова, немає іншого лічильника. |
| <code>View</code> | [RestorationView.cs:143:49](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L143)<br>RestorationView | Ціль ще не готова, немає іншого лічильника. |
| <code>Progress updates after the city is saved.</code> | [RestorationView.cs:144:22](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L144)<br>RestorationView | Типова підказка або дія за відсутності конкретнішої дії. |
| <code>Close</code> | [RestorationView.cs:145:24](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L145)<br>RestorationView | Типова підказка або дія за відсутності конкретнішої дії. |
| <code>Ironworks Data Gate</code> | [RestorationView.cs:159:69](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L159)<br>Site | Умова розчищення воріт в Ironworks. |
| <code>Inner Ring B</code> | [RestorationView.cs:159:93](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L159)<br>Site | Умова розчищення внутрішнього кільця в City Core. |
| <code>Open</code> | [RestorationView.cs:161:39](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L161)<br>Site | Ділянка відкрита. |
| <code>In progress</code> | [RestorationView.cs:161:55](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L161)<br>Site | Ділянка зарезервована під роботу. |
| <code>Blocked</code> | [RestorationView.cs:161:71](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L161)<br>Site | Ділянка ще заблокована. |
| <code>CLEARANCE  /  </code> | [RestorationView.cs:173:30](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L173)<br>Site | Заголовок вартості розчищення першої доступної ділянки, дописується час. |
| <code>$&quot;Lv. {b.Level} / {b.RequireLevel}&quot;</code> | [RestorationView.cs:178:48](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L178)<br>Site | Перед розчищенням необхідно підняти рівень будівлі. |
| <code>Open Data Gate</code> | [RestorationView.cs:193:62](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L193)<br>Site | Можна відкрити ворота в Ironworks. |
| <code>Clear Inner Ring B</code> | [RestorationView.cs:193:81](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L193)<br>Site | Можна розчистити внутрішнє кільце в City Core. |
| <code>Review the clearance cost at the site.</code> | [RestorationView.cs:194:20](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L194)<br>Site | Вимоги до розчищення виконано. Перевірка вартості або готовність цільової ділянки. |
| <code>Ready</code> | [RestorationView.cs:198:25](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L198)<br>Site | Вимоги до розчищення виконано. Перевірка вартості або готовність цільової ділянки. |
| <code>Go to Ironworks</code> | [RestorationView.cs:200:68](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L200)<br>Site | Перехід до ділянки Ironworks. |
| <code>Go to City Core</code> | [RestorationView.cs:200:88](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L200)<br>Site | Перехід до ділянки City Core. |
| <code>Crews busy</code> | [RestorationView.cs:207:33](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L207)<br>ShowWork | Бракує бригади або місця в черзі. |
| <code>Check work</code> | [RestorationView.cs:207:48](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L207)<br>ShowWork | Замовлення для цієї ділянки вже існує. |
| <code>Wait for a free crew or waiting slot.</code> | [RestorationView.cs:208:33](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L208)<br>ShowWork | Бракує бригади або місця в черзі. |
| <code>This order is already in the work list.</code> | [RestorationView.cs:208:75](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L208)<br>ShowWork | Замовлення для цієї ділянки вже існує. |
| <code>View work queue</code> | [RestorationView.cs:210:22](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L210)<br>ShowWork | Перехід із цілі до черги робіт. |
| <code>Queue</code> | [RestorationView.cs:212:35](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L212)<br>ShowWork | Роботу ще не розпочато, таймера немає. |
| <code>Upgrade </code> | [RestorationView.cs:232:37](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L232)<br>Building | Потрібне покращення наявної споруди. Далі додається назва. |
| <code>Visit </code> | [RestorationView.cs:232:50](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L232)<br>Building | Потрібен перехід до споруди. Далі додається назва. |
| <code>$&quot;Raise {template.Name} to Lv. {level}.&quot;</code> | [RestorationView.cs:233:39](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L233)<br>Building | Підказка про потрібний рівень наявної будівлі. |
| <code>$&quot;View {template.Name}&quot;</code> | [RestorationView.cs:234:26](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L234)<br>Building | Кнопка відкриття наявної будівлі. |
| <code>Build </code> | [RestorationView.cs:244:20](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L244)<br>Building | Цільової споруди немає. Далі додається назва. |
| <code>Find a building site</code> | [RestorationView.cs:251:26](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L251)<br>Building | Можна обрати вільну ділянку під цільову споруду. |
| <code>$&quot;Select a site for {template.Name}.&quot;</code> | [RestorationView.cs:252:24](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L252)<br>Building | Можна обрати вільну ділянку під цільову споруду. |
| <code>No free site. Free a plot or clear rubble.</code> | [RestorationView.cs:256:24](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L256)<br>Building | Немає вільної ділянки. Пропозиція звільнити місце або переглянути будівлі. |
| <code>View buildings</code> | [RestorationView.cs:258:26](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L258)<br>Building | Немає вільної ділянки. Пропозиція звільнити місце або переглянути будівлі. |
| <code>$&quot;Spend {type} or expand storage to make room.&quot;</code> | [RestorationView.cs:280:24](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L280)<br>Supply | Склад повний або його місткість менша за необхідний запас. |
| <code>$&quot;Need {input.Type}&quot;</code> | [RestorationView.cs:290:28](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L290)<br>Supply | Виробництво зупинилось через брак вхідного ресурсу, знайдено постачальника. |
| <code>$&quot;{producer.Name} needs {input.Type}. Restore its supply.&quot;</code> | [RestorationView.cs:291:28](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L291)<br>Supply | Виробництво зупинилось через брак вхідного ресурсу, знайдено постачальника. |
| <code>$&quot;No {type} gain. Check inputs and consumption.&quot;</code> | [RestorationView.cs:296:28](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L296)<br>Supply | Немає приросту ресурсу й не визначено постачальника для переходу. |
| <code>Produce </code> | [RestorationView.cs:303:36](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L303)<br>Supply | Ціль враховує виробництво за весь час. |
| <code>Collect </code> | [RestorationView.cs:303:49](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L303)<br>Supply | Ціль враховує поточний запас. |
| <code>$&quot;{Amount(Math.Ceiling(missing))} more {type} needed.&quot;</code> | [RestorationView.cs:304:24](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L304)<br>Supply | Є приріст, показано дефіцит для виконання цілі. |
| <code>$&quot; About {WorkDisplay.Clock((long)Math.Ceiling(missing * 60 / rate))} at this rate.&quot;</code> | [RestorationView.cs:306:29](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L306)<br>Supply | Додаток до підказки з оцінкою часу за додатного балансу. |
| <code>REWARD</code> | [RestorationPopup.cs:103:96](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L103)<br>Build | Підпис блоку нагороди. |
| <code>Back</code> | [RestorationPopup.cs:112:28](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L112)<br>Build | Повернення з підтвердження поставки до вимог. |
| <code>Conditions changed. Check supplies and try again.</code> | [RestorationPopup.cs:155:31](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L155)<br>Act | Умови змінилися до відкриття підтвердження. |
| <code>OBJECTIVE COMPLETE</code> | [RestorationPopup.cs:175:38](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L175)<br>Submit | Успішна поставка завершила ціль, нагороду нараховано. Для фіналу є окремий екран. |
| <code>Supplies delivered. Reward applied.</code> | [RestorationPopup.cs:176:35](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L176)<br>Submit | Успішна поставка завершила ціль, нагороду нараховано. Для фіналу є окремий екран. |
| <code>Continue</code> | [RestorationPopup.cs:177:32](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L177)<br>Submit | Успішна поставка завершила ціль, нагороду нараховано. Для фіналу є окремий екран. |
| <code>Contribution saved. Check the remaining amounts.</code> | [RestorationPopup.cs:182:51](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L182)<br>Submit | Записано частковий внесок, ціль ще не виконано. |
| <code>Save failed. No supplies sent. Review and retry.</code> | [RestorationPopup.cs:183:50](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L183)<br>Submit | Не вдалося зберегти прогрес, постачання скасовано. |
| <code>Conditions changed. Review the delivery again.</code> | [RestorationPopup.cs:184:26](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L184)<br>Submit | Перед відправленням змінилися умови поставки. |
| <code>CITY RESTORED</code> | [RestorationPopup.cs:193:30](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L193)<br>ShowFinale | Фінальний екран відновлення міста, підсумки поставок і перехід до журналу. |
| <code>Headquarters restored</code> | [RestorationPopup.cs:196:27](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L196)<br>ShowFinale | Фінальний екран відновлення міста, підсумки поставок і перехід до журналу. |
| <code>TOTAL SUPPLIES DELIVERED</code> | [RestorationPopup.cs:199:21](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L199)<br>ShowFinale | Фінальний екран відновлення міста, підсумки поставок і перехід до журналу. |
| <code>CITY ARCHIVE</code> | [RestorationPopup.cs:203:21](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L203)<br>ShowFinale | Фінальний екран відновлення міста, підсумки поставок і перехід до журналу. |
| <code>Journal entries</code> | [RestorationPopup.cs:205:41](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L205)<br>ShowFinale | Фінальний екран відновлення міста, підсумки поставок і перехід до журналу. |
| <code>Your city keeps growing. Open the Journal to revisit the archive.</code> | [RestorationPopup.cs:207:27](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L207)<br>ShowFinale | Фінальний екран відновлення міста, підсумки поставок і перехід до журналу. |
| <code>Continue</code> | [RestorationPopup.cs:208:24](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L208)<br>ShowFinale | Фінальний екран відновлення міста, підсумки поставок і перехід до журналу. |
| <code>RESTORATION PROTOCOL</code> | [RestorationPopup.cs:225:48](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L225)<br>Render | Звичайний перегляд цілі. |
| <code>CONFIRM DELIVERY</code> | [RestorationPopup.cs:225:73](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L225)<br>Render | Перевірка суми перед відправленням. |
| <code>REQUIREMENTS</code> | [RestorationPopup.cs:239:23](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L239)<br>Render | Група вимог у деталях цілі. |
| <code>DELIVERY</code> | [RestorationPopup.cs:241:23](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L241)<br>Render | Група необхідних поставок у деталях цілі. |
| <code>SEND SUPPLIES</code> | [RestorationPopup.cs:248:25](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L248)<br>Render | Підтвердження поставки, показано витрату та залишок. |
| <code>REMAINING STOCK</code> | [RestorationPopup.cs:251:25](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L251)<br>Render | Підтвердження поставки, показано витрату та залишок. |
| <code>Confirm to complete this objective.</code> | [RestorationPopup.cs:259:60](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L259)<br>Render | Поставка закриває всю ціль. |
| <code>Partial delivery. The reward unlocks after full payment.</code> | [RestorationPopup.cs:260:21](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L260)<br>Render | Суми вистачає тільки на частковий внесок. |
| <code>Deliver</code> | [RestorationPopup.cs:261:57](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L261)<br>Render | Кнопка повної поставки. |
| <code>Contribute</code> | [RestorationPopup.cs:261:69](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L261)<br>Render | Кнопка часткового внеску. |

### Роботи та черга

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>City Core</code> | [WorkDisplay.cs:16:38](../X-Idle/Assets/Scripts/UI/Controller/WorkDisplay.cs#L16)<br>District | Робота в центральному районі. |
| <code>Old Town</code> | [WorkDisplay.cs:17:37](../X-Idle/Assets/Scripts/UI/Controller/WorkDisplay.cs#L17)<br>District | Робота в старому місті. |
| <code>Clear rubble</code> | [WorkDisplay.cs:24:24](../X-Idle/Assets/Scripts/UI/Controller/WorkDisplay.cs#L24)<br>Title | Назва роботи з розчищення завалу. |
| <code>Building</code> | [WorkDisplay.cs:29:35](../X-Idle/Assets/Scripts/UI/Controller/WorkDisplay.cs#L29)<br>Title | Не знайдено шаблон будівлі для роботи. |
| <code>$&quot;{name}  Lv. {job.TargetLevel}&quot;</code> | [WorkDisplay.cs:30:62](../X-Idle/Assets/Scripts/UI/Controller/WorkDisplay.cs#L30)<br>Title | Покращення в черзі або офлайн-звіті. Вказано цільовий рівень. |
| <code>$&quot;CREWS    {m_data.ActiveJobs.Count}/{m_data.CrewCount}&quot;</code> | [WorkQueuePopup.cs:42:35](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L42)<br>Refresh | Заголовок активних робіт із кількістю зайнятих і доступних бригад. |
| <code>$&quot;WAITING    {queue.Count}/{m_data.QueueCapacity}&quot;</code> | [WorkQueuePopup.cs:64:37](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L64)<br>RefreshWaiting | Заголовок черги, якщо доступні місця очікування. |
| <code>Tap again to cancel the selected order</code> | [WorkQueuePopup.cs:65:52](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L65)<br>RefreshWaiting | Гравець уперше натиснув скасування замовлення. |
| <code>Waiting for resources or requirements</code> | [WorkQueuePopup.cs:66:83](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L66)<br>RefreshWaiting | Черга непорожня, є вільна бригада, проте бракує ресурсів або вимог. |
| <code>Select active work to visit its plot</code> | [WorkQueuePopup.cs:67:49](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L67)<br>RefreshWaiting | Є активні роботи, можна перейти до ділянки. |
| <code>Resources are spent when a crew starts work</code> | [WorkQueuePopup.cs:68:19](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L68)<br>RefreshWaiting | Немає активних робіт, пояснення моменту оплати. |
| <code>Confirm cancel</code> | [WorkQueuePopup.cs:74:68](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L74)<br>RefreshWaiting | Повторне натискання підтвердить скасування. |
| <code>Cancel</code> | [WorkQueuePopup.cs:74:87](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L74)<br>RefreshWaiting | Початок скасування роботи в черзі. |

## Логіка за текстом · 22

### Будівлі

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>$&quot;+{DataUtility.ValueToString(DataUtility.GetProductionAmount(mainBuildings.ElementAt(0), buildingModel, userBuildingsData.Economy, level) * 60)} /m&quot;</code> | [BuildingInfoBuilder.cs:55:27](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L55)<br>GetBuildingInfo | Значення виробництва або споживання з одиницею виміру потрапляє в модель. Інтерфейс розбирає цей рядок. |
| <code>$&quot;-{DataUtility.ValueToString(DataUtility.GetResourceUse(resourcesUseModel, buildingModel, level, userBuildingsData.Economy) * 60)} /m&quot;</code> | [BuildingInfoBuilder.cs:67:35](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L67)<br>GetBuildingInfo | Значення виробництва або споживання з одиницею виміру потрапляє в модель. Інтерфейс розбирає цей рядок. |
| <code>$&quot;{DataUtility.ValueToString(DataUtility.GetProductionAmount(mainBuilding, buildingModel, userBuildingsData.Economy) * 60)}/m&quot;</code> | [BuildingInfoBuilder.cs:123:31](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L123)<br>GetProductionInfoModel | Значення виробництва або споживання з одиницею виміру потрапляє в модель. Інтерфейс розбирає цей рядок. |
| <code>$&quot;{DataUtility.ValueToString(DataUtility.GetProductionAmount(mainBuilding, buildingModel, userBuildingsData.Economy, buildingModel.Level + 1) * 60)}/m&quot;</code> | [BuildingInfoBuilder.cs:124:28](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L124)<br>GetProductionInfoModel | Значення виробництва або споживання з одиницею виміру потрапляє в модель. Інтерфейс розбирає цей рядок. |
| <code>$&quot;-{DataUtility.ValueToString(currentUse)}/m&quot;</code> | [BuildingInfoBuilder.cs:151:110](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L151)<br>GetUseResourcesModels | Значення виробництва або споживання з одиницею виміру потрапляє в модель. Інтерфейс розбирає цей рядок. |
| <code>$&quot;-{DataUtility.ValueToString(nextUse)}/m&quot;</code> | [BuildingInfoBuilder.cs:152:25](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L152)<br>GetUseResourcesModels | Значення виробництва або споживання з одиницею виміру потрапляє в модель. Інтерфейс розбирає цей рядок. |
| <code>/m</code> | [BuildingInfoPopup.cs:49:92](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L49)<br>Show | Тип ефекту або виведення значення визначається за англійським суфіксом швидкості. |
| <code>Production</code> | [BuildingInfoPopup.cs:50:84](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L50)<br>Show | Дослівне порівняння з назвою ефекту вибирає опис та значок. Потрібен тип ефекту, незалежний від мови. |
| <code>Storage</code> | [BuildingInfoPopup.cs:51:81](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L51)<br>Show | Дослівне порівняння з назвою ефекту вибирає опис та значок. Потрібен тип ефекту, незалежний від мови. |
| <code> /m</code> | [BuildingInfoPopup.cs:89:40](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L89)<br>Show | Тип ефекту або виведення значення визначається за англійським суфіксом швидкості. |
| <code> /m</code> | [BuildingInfoPopup.cs:90:47](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L90)<br>Show | Пошук суфікса перед заміною одиниці. |
| <code>/m</code> | [UpgradeBuildingPopup.cs:49:62](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L49)<br>Show | З обох значень прибирається суфікс за хвилину перед показом стрілки. Перенести форматування з моделі в UI. |
| <code>/m</code> | [UpgradeBuildingPopup.cs:49:111](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L49)<br>Show | З обох значень прибирається суфікс за хвилину перед показом стрілки. Перенести форматування з моделі в UI. |
| <code>/m</code> | [UpgradeBuildingPopup.cs:58:51](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L58)<br>Show | З обох значень прибирається суфікс за хвилину перед показом стрілки. Перенести форматування з моделі в UI. |
| <code>/m</code> | [UpgradeBuildingPopup.cs:58:85](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L58)<br>Show | З обох значень прибирається суфікс за хвилину перед показом стрілки. Перенести форматування з моделі в UI. |

### Журнал та архів

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>Locales = { &quot;en&quot; }</code> | [DialogueCatalog.cs:31](../X-Idle/Assets/Scripts/Data/Narrative/DialogueCatalog.cs#L31)<br>DialogueCatalog | Початкова мова нового каталогу. Це код мови, не напис для перекладу. |
| <code>copy.Text == decision.Copy.Text</code> | [DialogueProgress.cs:223](../X-Idle/Assets/Scripts/Data/Narrative/DialogueProgress.cs#L223)<br>DialogueProgress | Перше прочитання зіставляє текст із копією. Зміна мови може завадити зарахуванню показу. Перевірити стабільний ID та версію. |
| <code>catalog.Locales[0] → First(...)</code> | [DialogueSelector.cs:39](../X-Idle/Assets/Scripts/Data/Narrative/DialogueSelector.cs#L39)<br>DialogueSelector | Під час вибору репліки зафіксовано першу мову каталогу. Зміна мови інтерфейсу сама не перемкне діалоги. |
| <code>catalog.Locales.All(...)</code> | [DialogueSelector.cs:62](../X-Idle/Assets/Scripts/Data/Narrative/DialogueSelector.cs#L62)<br>DialogueSelector | Відсутній або дубльований переклад у будь-якій оголошеній мові відсіює персонажа чи репліку до вибору. Не додавати uk до цього масиву без зміни перевірки. |
| <code>catalog.Locales[0] → First(...)</code> | [DialogueSelector.cs:82](../X-Idle/Assets/Scripts/Data/Narrative/DialogueSelector.cs#L82)<br>DialogueSelector | Під час вибору репліки зафіксовано першу мову каталогу. Зміна мови інтерфейсу сама не перемкне діалоги. |

### Навчання

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>{cost}, {building}</code> | [CityTutorial.cs:683](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L683)<br>CityTutorial | Заміна шаблонів у підказці залежить від точного написання параметрів. |
| <code>IndexOf(перенос рядка)</code> | [CityTutorialOverlay.cs:139](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorialOverlay.cs#L139)<br>CityTutorialOverlay | Перший перенос розділяє заголовок та інструкцію. Зберегти його у перекладі або виділити окремі поля. |

## Назва з enum · 27

### Будівлі

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>тип будівлі / ресурсу → ToString()</code> | [DataUtility.cs:146](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L146)<br>DataUtility | Запасний підпис у вимогах до будівництва за відсутності назви шаблону. |
| <code>тип будівлі / ресурсу → ToString()</code> | [DataUtility.cs:158](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L158)<br>DataUtility | Запасний підпис у вимогах до будівництва за відсутності назви шаблону. |
| <code>тип будівлі / ресурсу → ToString()</code> | [DataUtility.cs:197](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L197)<br>DataUtility | Запасний підпис у вимогах до покращення за відсутності назви шаблону. |
| <code>тип будівлі / ресурсу → ToString()</code> | [DataUtility.cs:206](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L206)<br>DataUtility | Запасний підпис у вимогах до покращення за відсутності назви шаблону. |
| <code>building.DistrictOwner.ToString()</code> | [BuildingListPopup.cs:72](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingListPopup.cs#L72)<br>BuildingListPopup | Район споруди у списку, балансі та переході, крім City Core та Old Town. |

### Ділянки

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>тип будівлі / ресурсу → ToString()</code> | [DataUtility.cs:396](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L396)<br>DataUtility | Запасний підпис у вимогах до ділянки за відсутності назви шаблону. |
| <code>тип будівлі / ресурсу → ToString()</code> | [DataUtility.cs:403](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L403)<br>DataUtility | Запасний підпис у вимогах до ділянки за відсутності назви шаблону. |

### Журнал та архів

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>Words(enum)</code> | [JournalPopup.cs:226](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L226)<br>JournalPopup | Район і тип споруди в контексті повідомлення. Регулярний вираз розбиває англомовний ідентифікатор за великими літерами. |
| <code>Words(enum)</code> | [JournalPopup.cs:227](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L227)<br>JournalPopup | Район і тип споруди в контексті повідомлення. Регулярний вираз розбиває англомовний ідентифікатор за великими літерами. |
| <code>Words(enum)</code> | [JournalPopup.cs:230](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L230)<br>JournalPopup | Район і тип споруди в контексті повідомлення. Регулярний вираз розбиває англомовний ідентифікатор за великими літерами. |
| <code>entry.Kind.ToString()</code> | [JournalPopup.cs:236](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L236)<br>JournalPopup | Дія у журналі для Built, Upgraded, Dismantled. |

### Карта та райони

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>args.District.DistrictName.ToString()</code> | [DistrictInfoPopup.cs:43](../X-Idle/Assets/Scripts/UI/Popup/Info/DistrictInfoPopup.cs#L43)<br>DistrictInfoPopup | Назва району в картці, крім City Core та Old Town. |

### Переходи

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>district</code> | [PopupManager.cs:155](../X-Idle/Assets/Scripts/UI/Popup/PopupManager.cs#L155)<br>PopupManager | Завіса переходу до району, крім City Core. |

### Протокол відновлення

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>site.District.ToString()</code> | [RestorationView.cs:99](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L99)<br>RestorationView | Район у вимозі доступу, включно з CityCore без пробілу. |
| <code>stock.Resource.ToString()</code> | [RestorationView.cs:110](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L110)<br>RestorationView | Назва запасу за відсутності однакової умови поставки. |
| <code>produced.Resource / line.Resource</code> | [RestorationView.cs:116](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L116)<br>RestorationView | Назва ресурсу у вимозі виробництва або поставці, іноді з резервом. |
| <code>produced.Resource / line.Resource</code> | [RestorationView.cs:123](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L123)<br>RestorationView | Назва ресурсу у вимозі виробництва або поставці, іноді з резервом. |
| <code>type / input.Type</code> | [RestorationView.cs:280](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L280)<br>RestorationView | Ресурс у підказці про склад, постачання, приріст або дефіцит. Необхідно підставляти локалізовану форму. |
| <code>type / input.Type</code> | [RestorationView.cs:290](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L290)<br>RestorationView | Ресурс у підказці про склад, постачання, приріст або дефіцит. Необхідно підставляти локалізовану форму. |
| <code>type / input.Type</code> | [RestorationView.cs:291](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L291)<br>RestorationView | Ресурс у підказці про склад, постачання, приріст або дефіцит. Необхідно підставляти локалізовану форму. |
| <code>type / input.Type</code> | [RestorationView.cs:296](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L296)<br>RestorationView | Ресурс у підказці про склад, постачання, приріст або дефіцит. Необхідно підставляти локалізовану форму. |
| <code>type / input.Type</code> | [RestorationView.cs:303](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L303)<br>RestorationView | Ресурс у підказці про склад, постачання, приріст або дефіцит. Необхідно підставляти локалізовану форму. |
| <code>type / input.Type</code> | [RestorationView.cs:304](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L304)<br>RestorationView | Ресурс у підказці про склад, постачання, приріст або дефіцит. Необхідно підставляти локалізовану форму. |
| <code>resource.ToString()</code> | [RestorationPopup.cs:201](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L201)<br>RestorationPopup | Загальна кількість відправленого ресурсу у фіналі. |
| <code>type.ToString()</code> | [RestorationPopup.cs:250](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L250)<br>RestorationPopup | Назва ресурсу у списку оплати та в залишку після поставки. |
| <code>type.ToString()</code> | [RestorationPopup.cs:256](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L256)<br>RestorationPopup | Назва ресурсу у списку оплати та в залишку після поставки. |

### Роботи та черга

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>job.DistrictOwner.ToString()</code> | [WorkDisplay.cs:18](../X-Idle/Assets/Scripts/UI/Controller/WorkDisplay.cs#L18)<br>WorkDisplay | Район роботи в черзі або звіті, крім City Core та Old Town. |

## Резерв / шаблон · 9

### Будівлі

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>Output</code> | [BuildingInfoBuilder.cs:89:44](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L89)<br>GetProductionInfoModel | Поле OutputInfoModel.BlockName для ефекту покращення. У коді UI не знайдено читання цього поля. |
| <code>Bonus</code> | [BuildingInfoBuilder.cs:102:33](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L102)<br>GetProductionInfoModel | Поле OutputInfoModel.BlockName для ефекту покращення. У коді UI не знайдено читання цього поля. |
| <code>Bonus</code> | [BuildingInfoBuilder.cs:111:33](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L111)<br>GetProductionInfoModel | Поле OutputInfoModel.BlockName для ефекту покращення. У коді UI не знайдено читання цього поля. |
| <code>Output</code> | [BuildingInfoBuilder.cs:117:33](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L117)<br>GetProductionInfoModel | Поле OutputInfoModel.BlockName для ефекту покращення. У коді UI не знайдено читання цього поля. |

### Про гру

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>ABOUT</code> | [AboutTemplate.cs:8:51](../X-Idle/Assets/Scripts/UI/Config/AboutTemplate.cs#L8)<br>m_title | Початкове значення поля шаблону. На екрані показується серіалізований AboutTemplate.asset. |
| <code>Developer</code> | [AboutTemplate.cs:12:60](../X-Idle/Assets/Scripts/UI/Config/AboutTemplate.cs#L12)<br>m_developerLabel | Початкове значення поля шаблону. На екрані показується серіалізований AboutTemplate.asset. |
| <code>Mad Byte Labs</code> | [AboutTemplate.cs:13:55](../X-Idle/Assets/Scripts/UI/Config/AboutTemplate.cs#L13)<br>m_developer | Початкове значення поля шаблону. На екрані показується серіалізований AboutTemplate.asset. |
| <code>Privacy Policy</code> | [AboutTemplate.cs:16:64](../X-Idle/Assets/Scripts/UI/Config/AboutTemplate.cs#L16)<br>m_privacyPolicyLabel | Початкове значення поля шаблону. На екрані показується серіалізований AboutTemplate.asset. |
| <code>Support</code> | [AboutTemplate.cs:20:58](../X-Idle/Assets/Scripts/UI/Config/AboutTemplate.cs#L20)<br>m_supportLabel | Початкове значення поля шаблону. На екрані показується серіалізований AboutTemplate.asset. |

## Формат · 66

### Баланс і ресурси

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>—</code> | [DataUtility.cs:443:24](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L443)<br>ValueToString | Числовий формат, позначка або складання значень у DataUtility. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>0.#</code> | [DataUtility.cs:468:61](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L468)<br>ValueToString | Числовий формат, позначка або складання значень у DataUtility. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>K</code> | [DataUtility.cs:474:30](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L474)<br>ValueToString | Скорочення великих чисел на HUD, у цінах і балансі. Узгодити єдину шкалу для обох мов. |
| <code>M</code> | [DataUtility.cs:477:30](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L477)<br>ValueToString | Скорочення великих чисел на HUD, у цінах і балансі. Узгодити єдину шкалу для обох мов. |
| <code>B</code> | [DataUtility.cs:480:30](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L480)<br>ValueToString | Скорочення великих чисел на HUD, у цінах і балансі. Узгодити єдину шкалу для обох мов. |
| <code>T</code> | [DataUtility.cs:483:30](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L483)<br>ValueToString | Скорочення великих чисел на HUD, у цінах і балансі. Узгодити єдину шкалу для обох мов. |
| <code>Q</code> | [DataUtility.cs:486:30](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L486)<br>ValueToString | Скорочення великих чисел на HUD, у цінах і балансі. Узгодити єдину шкалу для обох мов. |
| <code>G</code> | [DataUtility.cs:489:30](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L489)<br>ValueToString | Скорочення великих чисел на HUD, у цінах і балансі. Узгодити єдину шкалу для обох мов. |
| <code>$&quot;{number}{suffix}&quot;</code> | [DataUtility.cs:493:20](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L493)<br>ValueToString | Числовий формат, позначка або складання значень у DataUtility. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{DataUtility.ValueToString(item.Stored)} / {DataUtility.ValueToString(item.Capacity)}&quot;</code> | [ResourceBalancePopup.cs:53:30](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceBalancePopup.cs#L53)<br>Refresh | Числовий формат, позначка або складання значень у ResourceBalancePopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{Rates(flow.Actual, flow.Target)}   {(open ? &quot;−&quot; : &quot;+&quot;)}&quot;</code> | [ResourceBalancePopup.cs:76:40](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceBalancePopup.cs#L76)<br>Section | Числовий формат, позначка або складання значень у ResourceBalancePopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{DataUtility.ValueToString(actual)} / {DataUtility.ValueToString(target)}&quot;</code> | [ResourceBalancePopup.cs:99:13](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceBalancePopup.cs#L99)<br>Rates | Числовий формат, позначка або складання значень у ResourceBalancePopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{DataUtility.ValueToString(model.CurrentAmount)} / {DataUtility.ValueToString(model.StorageCapacity)}&quot;</code> | [ResourceInfoPopup.cs:46:21](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceInfoPopup.cs#L46)<br>Show | Числовий формат, позначка або складання значень у ResourceInfoPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |

### Будівлі

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>$&quot;{buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.Name}&quot;</code> | [BuildingInfoBuilder.cs:37:25](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L37)<br>GetBuildingInfo | Числовий формат, позначка або складання значень у BuildingInfoBuilder. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{level * buildingModel.Template.BuildingContext.BuildingProduction.LevelMultiplier * 100}%&quot;</code> | [BuildingInfoBuilder.cs:38:27](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L38)<br>GetBuildingInfo | Числовий формат, позначка або складання значень у BuildingInfoBuilder. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.Name}&quot;</code> | [BuildingInfoBuilder.cs:44:25](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L44)<br>GetBuildingInfo | Числовий формат, позначка або складання значень у BuildingInfoBuilder. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{DataUtility.ValueToString(userBuildingsData.Economy.Capacity(DataUtility.GetWarehouseBonus(level)))}&quot;</code> | [BuildingInfoBuilder.cs:45:27](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L45)<br>GetBuildingInfo | Числовий формат, позначка або складання значень у BuildingInfoBuilder. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{buildingModel.Template.BuildingContext.BuildingProduction.ResourcesTemplate.Name}&quot;</code> | [BuildingInfoBuilder.cs:54:25](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L54)<br>GetBuildingInfo | Числовий формат, позначка або складання значень у BuildingInfoBuilder. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{resourcesUseModel.GameResource.Name}&quot;</code> | [BuildingInfoBuilder.cs:66:33](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L66)<br>GetBuildingInfo | Числовий формат, позначка або складання значень у BuildingInfoBuilder. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>—</code> | [BuildingInfoBuilder.cs:89:54](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L89)<br>GetProductionInfoModel | Підпис або заглушка в моделі покращення. Перевірити, чи використовується цей параметр у поточній картці. |
| <code>—</code> | [BuildingInfoBuilder.cs:89:83](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L89)<br>GetProductionInfoModel | Підпис або заглушка в моделі покращення. Перевірити, чи використовується цей параметр у поточній картці. |
| <code>—</code> | [BuildingInfoBuilder.cs:89:88](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L89)<br>GetProductionInfoModel | Підпис або заглушка в моделі покращення. Перевірити, чи використовується цей параметр у поточній картці. |
| <code>$&quot;{buildingModel.Level * buildingModel.Template.BuildingContext.BuildingProduction.LevelMultiplier * 100}%&quot;</code> | [BuildingInfoBuilder.cs:104:25](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L104)<br>GetProductionInfoModel | Числовий формат, позначка або складання значень у BuildingInfoBuilder. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{(buildingModel.Level + 1) * buildingModel.Template.BuildingContext.BuildingProduction.LevelMultiplier * 100}%&quot;</code> | [BuildingInfoBuilder.cs:106:25](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L106)<br>GetProductionInfoModel | Числовий формат, позначка або складання значень у BuildingInfoBuilder. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{DataUtility.ValueToString(userBuildingsData.Economy.Capacity(DataUtility.GetWarehouseBonus(buildingModel.Level)))}&quot;</code> | [BuildingInfoBuilder.cs:112:31](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L112)<br>GetProductionInfoModel | Числовий формат, позначка або складання значень у BuildingInfoBuilder. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{DataUtility.ValueToString(userBuildingsData.Economy.Capacity(DataUtility.GetWarehouseBonus(buildingModel.Level + 1)))}&quot;</code> | [BuildingInfoBuilder.cs:113:28](../X-Idle/Assets/Scripts/Data/Utility/BuildingInfoBuilder.cs#L113)<br>GetProductionInfoModel | Числовий формат, позначка або складання значень у BuildingInfoBuilder. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{DataUtility.ValueToString(loss.Amount)} {loss.ResourceName}&quot;</code> | [ConfirmDismantlePopup.cs:39:21](../X-Idle/Assets/Scripts/UI/Popup/Confirmation/ConfirmDismantlePopup.cs#L39)<br>RefreshDescription | Числовий формат, позначка або складання значень у ConfirmDismantlePopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>&lt;0.01</code> | [CreateBuildingPopup.cs:146:41](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L146)<br>FormatCost | Числовий формат, позначка або складання значень у CreateBuildingPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>0.##</code> | [CreateBuildingPopup.cs:146:67](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L146)<br>FormatCost | Числовий формат, позначка або складання значень у CreateBuildingPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{FormatCost(resource.RequireAmount)} {resource.Name}&quot;</code> | [CreateBuildingPopup.cs:185:25](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L185)<br>ShowRequirements | Числовий формат, позначка або складання значень у CreateBuildingPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{(int)(condition.Efficiency * 100)}%&quot;</code> | [BuildingInfoPopup.cs:133:43](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L133)<br>DisplayCondition | Числовий формат, позначка або складання значень у BuildingInfoPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{rates}   ›\n&lt;size=85%&gt;{status}&lt;/size&gt;&quot;</code> | [BuildingListPopup.cs:76:88](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingListPopup.cs#L76)<br>AddBuilding | Розгорнутий баланс, показник і стан виробництва. |
| <code>$&quot;{group.Count()}    {(open ? &quot;−&quot; : &quot;+&quot;)}&quot;</code> | [BuildingsPopup.cs:34:48](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingsPopup.cs#L34)<br>Refresh | Числовий формат, позначка або складання значень у BuildingsPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{DataUtility.ValueToString(resource.Count)} / {DataUtility.ValueToString(resource.RequireAmount)}&quot;</code> | [LockedPlaceholderPopup.cs:58:91](../X-Idle/Assets/Scripts/UI/Popup/Locked/LockedPlaceholderPopup.cs#L58)<br>Show | Числовий формат, позначка або складання значень у LockedPlaceholderPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{output.Resource.CurrentOutput.Replace(&quot;/m&quot;, &quot;&quot;)} → {output.Resource.NextOutput.Replace(&quot;/m&quot;, &quot;&quot;)}&quot;</code> | [UpgradeBuildingPopup.cs:49:21](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L49)<br>Show | Числовий формат, позначка або складання значень у UpgradeBuildingPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{output.Storage.CurrentOutput} → {output.Storage.NextOutput}&quot;</code> | [UpgradeBuildingPopup.cs:54:23](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L54)<br>Show | Числовий формат, позначка або складання значень у UpgradeBuildingPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{use.CurrentUse.Replace(&quot;/m&quot;, &quot;&quot;)} → {use.NextUse.Replace(&quot;/m&quot;, &quot;&quot;)}&quot;</code> | [UpgradeBuildingPopup.cs:58:25](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L58)<br>Show | Числовий формат, позначка або складання значень у UpgradeBuildingPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{DataUtility.ValueToString(resource.Count)} / {DataUtility.ValueToString(resource.RequireAmount)}&quot;</code> | [UpgradeBuildingPopup.cs:75:25](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L75)<br>Show | Числовий формат, позначка або складання значень у UpgradeBuildingPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |

### Журнал та архів

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>$&quot;{m_page + 1} / {pages}&quot;</code> | [JournalPopup.cs:167:45](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L167)<br>ShowList | Числовий формат, позначка або складання значень у JournalPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |

### Звіт за час відсутності

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>$&quot;{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}&quot;</code> | [OfflineRewardPopup.cs:49:32](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L49)<br>Populate | Числовий формат, позначка або складання значень у OfflineRewardPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;+{DataUtility.ValueToString(entry.Amount)}&quot;</code> | [OfflineRewardPopup.cs:54:74](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L54)<br>Populate | Числовий формат, позначка або складання значень у OfflineRewardPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{amount} / {capacity}&quot;</code> | [OfflineRewardPopup.cs:67:72](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L67)<br>Populate | Числовий формат, позначка або складання значень у OfflineRewardPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{WorkDisplay.Title(job)}\n&lt;size=80%&gt;{WorkDisplay.District(job)}&lt;/size&gt;&quot;</code> | [OfflineRewardPopup.cs:109:17](../X-Idle/Assets/Scripts/UI/Popup/Offline/OfflineRewardPopup.cs#L109)<br>AddWork | Числовий формат, позначка або складання значень у OfflineRewardPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |

### Карта та райони

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>—</code> | [CityInfoPopup.cs:51:63](../X-Idle/Assets/Scripts/UI/Popup/Info/CityInfoPopup.cs#L51)<br>Show | Штаб не знайдено. |

### Меню

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>99+</code> | [MenuController.cs:41:51](../X-Idle/Assets/Scripts/UI/Controller/MenuController.cs#L41)<br>SetUnread | Числовий формат, позначка або складання значень у MenuController. Перевірити одиниці, порядок, роздільники й підставлені назви. |

### Навчання

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>$&quot;{DataUtility.ValueToString(cost.RequireAmount)} {cost.Name}&quot;</code> | [CityTutorial.cs:648:26](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorial.cs#L648)<br>CanAfford | Числовий формат, позначка або складання значень у CityTutorial. Перевірити одиниці, порядок, роздільники й підставлені назви. |

### Налаштування

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>$&quot;{(int)(m_soundEffect.VolumeSlider.value * 100)}%&quot;</code> | [SettingsPopup.cs:30:50](../X-Idle/Assets/Scripts/UI/Popup/Settings/SettingsPopup.cs#L30)<br>OnEnable | Числовий формат, позначка або складання значень у SettingsPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{(int)(m_soundMusic.VolumeSlider.value * 100)}%&quot;</code> | [SettingsPopup.cs:32:49](../X-Idle/Assets/Scripts/UI/Popup/Settings/SettingsPopup.cs#L32)<br>OnEnable | Числовий формат, позначка або складання значень у SettingsPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{(int)(volume * 100)}%&quot;</code> | [SettingsPopup.cs:37:54](../X-Idle/Assets/Scripts/UI/Popup/Settings/SettingsPopup.cs#L37)<br>OnEnable | Числовий формат, позначка або складання значень у SettingsPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{(int)(volume * 100)}%&quot;</code> | [SettingsPopup.cs:42:53](../X-Idle/Assets/Scripts/UI/Popup/Settings/SettingsPopup.cs#L42)<br>OnEnable | Числовий формат, позначка або складання значень у SettingsPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |

### Протокол відновлення

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>$&quot;{preview.Step:00}&quot;</code> | [RestorationHud.cs:132:27](../X-Idle/Assets/Scripts/UI/Controller/RestorationHud.cs#L132)<br>Refresh | Числовий формат, позначка або складання значень у RestorationHud. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>N0</code> | [RestorationView.cs:53:40](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L53)<br>Amount | Числовий формат, позначка або складання значень у RestorationView. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{have} / {need}&quot;</code> | [RestorationView.cs:87:68](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L87)<br>RestorationView | Прогрес кількості або рівня споруд. |
| <code>$&quot;{Amount(have)} / {Amount(need)}&quot;</code> | [RestorationView.cs:149:24](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L149)<br>Resource | Числовий формат, позначка або складання значень у RestorationView. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{Amount(have)} / {Amount(need)}&quot;</code> | [RestorationView.cs:153:21](../X-Idle/Assets/Scripts/UI/Controller/RestorationView.cs#L153)<br>Progress | Числовий формат, позначка або складання значень у RestorationView. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>N2</code> | [RestorationPopup.cs:255:57](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L255)<br>Render | Числовий формат, позначка або складання значень у RestorationPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{Units(have)}  →  {Units(have - amount)}&quot;</code> | [RestorationPopup.cs:256:66](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L256)<br>Render | Числовий формат, позначка або складання значень у RestorationPopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |

### Роботи та черга

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>—</code> | [WorkDisplay.cs:35:88](../X-Idle/Assets/Scripts/UI/Controller/WorkDisplay.cs#L35)<br>Duration | Числовий формат, позначка або складання значень у WorkDisplay. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}&quot;</code> | [WorkDisplay.cs:38:15](../X-Idle/Assets/Scripts/UI/Controller/WorkDisplay.cs#L38)<br>Clock | Числовий формат, позначка або складання значень у WorkDisplay. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{seconds / 60:00}:{seconds % 60:00}&quot;</code> | [WorkDisplay.cs:39:15](../X-Idle/Assets/Scripts/UI/Controller/WorkDisplay.cs#L39)<br>Clock | Числовий формат, позначка або складання значень у WorkDisplay. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{m_counts.active}/{m_counts.crews}&quot;</code> | [WorkMarker.cs:106:28](../X-Idle/Assets/Scripts/UI/Controller/WorkMarker.cs#L106)<br>Refresh | Числовий формат, позначка або складання значень у WorkMarker. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{m_counts.waiting}/{m_counts.capacity}&quot;</code> | [WorkMarker.cs:108:30](../X-Idle/Assets/Scripts/UI/Controller/WorkMarker.cs#L108)<br>Refresh | Числовий формат, позначка або складання значень у WorkMarker. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;#{m_position}&quot;</code> | [WorkMarker.cs:170:36](../X-Idle/Assets/Scripts/UI/Controller/WorkMarker.cs#L170)<br>Bind | Числовий формат, позначка або складання значень у WorkMarker. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{WorkDisplay.Title(job)}\n&lt;size=80%&gt;{WorkDisplay.District(job)}&lt;/size&gt;&quot;</code> | [WorkQueuePopup.cs:56:13](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L56)<br>Title | Числовий формат, позначка або складання значень у WorkQueuePopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;#{i + 1}  {Title(job)}&quot;</code> | [WorkQueuePopup.cs:74:31](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L74)<br>RefreshWaiting | Числовий формат, позначка або складання значень у WorkQueuePopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |
| <code>$&quot;{WorkDisplay.Clock(seconds)}   ›&quot;</code> | [WorkQueuePopup.cs:110:30](../X-Idle/Assets/Scripts/UI/Popup/Info/WorkQueuePopup.cs#L110)<br>UpdateClocks | Числовий формат, позначка або складання значень у WorkQueuePopup. Перевірити одиниці, порядок, роздільники й підставлені назви. |

## Джерело даних · 68

### Баланс і ресурси

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>m_skrapLabel.text = DataUtility.ValueToString(userResources.GetGameResourceValue(GameResourceType.Scrap))</code> | [ResourcesViewController.cs:60:13](../X-Idle/Assets/Scripts/UI/Controller/ResourcesViewController.cs#L60)<br>UpdateUserResources | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_energyLabel.text = DataUtility.ValueToString(userResources.GetGameResourceValue(GameResourceType.Energy))</code> | [ResourcesViewController.cs:61:13](../X-Idle/Assets/Scripts/UI/Controller/ResourcesViewController.cs#L61)<br>UpdateUserResources | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_foodLabel.text = DataUtility.ValueToString(userResources.GetGameResourceValue(GameResourceType.Food))</code> | [ResourcesViewController.cs:62:13](../X-Idle/Assets/Scripts/UI/Controller/ResourcesViewController.cs#L62)<br>UpdateUserResources | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_waterLabel.text = DataUtility.ValueToString(userResources.GetGameResourceValue(GameResourceType.Water))</code> | [ResourcesViewController.cs:63:13](../X-Idle/Assets/Scripts/UI/Controller/ResourcesViewController.cs#L63)<br>UpdateUserResources | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_partsLabel.text = DataUtility.ValueToString(userResources.GetGameResourceValue(GameResourceType.Parts))</code> | [ResourcesViewController.cs:64:13](../X-Idle/Assets/Scripts/UI/Controller/ResourcesViewController.cs#L64)<br>UpdateUserResources | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_dataLabel.text = DataUtility.ValueToString(userResources.GetGameResourceValue(GameResourceType.Data))</code> | [ResourcesViewController.cs:65:13](../X-Idle/Assets/Scripts/UI/Controller/ResourcesViewController.cs#L65)<br>UpdateUserResources | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_resourceName.text = model.ResourceName.ToUpperInvariant()</code> | [ResourceInfoPopup.cs:27:17](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceInfoPopup.cs#L27)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_resourceDescription.text = model.ResourceDescription</code> | [ResourceInfoPopup.cs:29:17](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceInfoPopup.cs#L29)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_buildingNameName.text = model.ProductionBuildingName</code> | [ResourceInfoPopup.cs:31:17](../X-Idle/Assets/Scripts/UI/Popup/Info/ResourceInfoPopup.cs#L31)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |

### Будівлі

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>label.text = title</code> | [MenuElementController.cs:39:13](../X-Idle/Assets/Scripts/UI/Controller/MenuElementController.cs#L39)<br>CreateItem | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_description.text = message</code> | [ConfirmDismantlePopup.cs:44:13](../X-Idle/Assets/Scripts/UI/Popup/Confirmation/ConfirmDismantlePopup.cs#L44)<br>RefreshDescription | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_name.text = model.BuildingModel.Template.Name</code> | [ConfirmDismantlePopup.cs:54:17](../X-Idle/Assets/Scripts/UI/Popup/Confirmation/ConfirmDismantlePopup.cs#L54)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_name.text = template.Name</code> | [BuildingElement.cs:30:13](../X-Idle/Assets/Scripts/UI/Popup/Create/BuildingElement.cs#L30)<br>Init | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_buildingName.text = template.Name</code> | [CreateBuildingPopup.cs:106:13](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L106)<br>Select | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_buildingDescription.text = template.ShortDescription</code> | [CreateBuildingPopup.cs:107:13](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L107)<br>Select | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_reason.text = reason ?? string.Empty</code> | [CreateBuildingPopup.cs:196:13](../X-Idle/Assets/Scripts/UI/Popup/Create/CreateBuildingPopup.cs#L196)<br>ShowRequirements | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_name.text = model.Name</code> | [BuildingInfoPopup.cs:46:17](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L46)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_description.text = model.Description</code> | [BuildingInfoPopup.cs:70:21](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L70)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_conditionValue.text = ProductionStatus.Label(condition.Limit, condition.Efficiency == 0)</code> | [BuildingInfoPopup.cs:131:13](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingInfoPopup.cs#L131)<br>DisplayCondition | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_title.text = title</code> | [BuildingListRow.cs:29:13](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingListRow.cs#L29)<br>Bind | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_value.text = value</code> | [BuildingListRow.cs:30:13](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingListRow.cs#L30)<br>Bind | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_storage.text = storage</code> | [BuildingListRow.cs:34:17](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingListRow.cs#L34)<br>Bind | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_value.text = value</code> | [BuildingListRow.cs:40:49](../X-Idle/Assets/Scripts/UI/Popup/Info/BuildingListRow.cs#L40)<br>SetValue | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_buildingName.text = building.Template.Name</code> | [GoToBuildingPopup.cs:35:13](../X-Idle/Assets/Scripts/UI/Popup/Info/GoToBuildingPopup.cs#L35)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_district.text = district</code> | [GoToBuildingPopup.cs:36:13](../X-Idle/Assets/Scripts/UI/Popup/Info/GoToBuildingPopup.cs#L36)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_name.text = text</code> | [InfoElement.cs:20:13](../X-Idle/Assets/Scripts/UI/Popup/Info/InfoElement.cs#L20)<br>Init | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_value.text = value</code> | [InfoElement.cs:21:13](../X-Idle/Assets/Scripts/UI/Popup/Info/InfoElement.cs#L21)<br>Init | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_value.text = value</code> | [InfoElement.cs:42:13](../X-Idle/Assets/Scripts/UI/Popup/Info/InfoElement.cs#L42)<br>InitValue | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_name.text = model.BuildingModel.Template.Name</code> | [SelectBuildingPopup.cs:32:17](../X-Idle/Assets/Scripts/UI/Popup/Select/SelectBuildingPopup.cs#L32)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_lable.text = message</code> | [RequiredElementView.cs:32:13](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/RequiredElementView.cs#L32)<br>Init | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_buildingName.text = model.Name</code> | [UpgradeBuildingPopup.cs:42:13](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UpgradeBuildingPopup.cs#L42)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_name.text =name</code> | [UseInfoElement.cs:24:13](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UseInfoElement.cs#L24)<br>Init | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_current.text = current</code> | [UseInfoElement.cs:25:13](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UseInfoElement.cs#L25)<br>Init | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_next.text = next</code> | [UseInfoElement.cs:26:13](../X-Idle/Assets/Scripts/UI/Popup/Upgrade/UseInfoElement.cs#L26)<br>Init | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |

### Журнал та архів

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>m_name.text = card.Speaker</code> | [DialogueCardView.cs:103:13](../X-Idle/Assets/Scripts/UI/Controller/DialogueCardView.cs#L103)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_role.text = card.Role</code> | [DialogueCardView.cs:104:13](../X-Idle/Assets/Scripts/UI/Controller/DialogueCardView.cs#L104)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_message.text = card.Text</code> | [DialogueCardView.cs:105:13](../X-Idle/Assets/Scripts/UI/Controller/DialogueCardView.cs#L105)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_title.text = title</code> | [JournalPopup.cs:115:13](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L115)<br>SelectPane | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_name.text = entry.Speaker</code> | [JournalPopup.cs:215:13](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L215)<br>OpenEntry | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_role.text = entry.Role</code> | [JournalPopup.cs:216:13](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L216)<br>OpenEntry | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_context.text = Context(entry)</code> | [JournalPopup.cs:217:13](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L217)<br>OpenEntry | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_text.text = entry.Text</code> | [JournalPopup.cs:218:13](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L218)<br>OpenEntry | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_speaker.text = entry.Speaker</code> | [JournalPopup.cs:307:17](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L307)<br>Bind | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_event.text = Context(entry)</code> | [JournalPopup.cs:309:17](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L309)<br>Bind | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_copy.text = entry.Text.Replace(&#x27;\n&#x27;, &#x27; &#x27;)</code> | [JournalPopup.cs:310:17](../X-Idle/Assets/Scripts/UI/Popup/Info/JournalPopup.cs#L310)<br>Bind | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |

### Звіт за час відсутності

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>goal.Title</code> | [ApplicationData.cs:502](../X-Idle/Assets/Scripts/Data/ApplicationData.cs#L502)<br>ApplicationData | Звіт отримує готову назву цілі. Для зміни мови варто зберігати зв’язок з ID. |

### Карта та райони

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>m_resourceValues[i].text = DataUtility.ValueToString(resources.GetGameResourceValue(Resources[i]))</code> | [CityInfoPopup.cs:102:17](../X-Idle/Assets/Scripts/UI/Popup/Info/CityInfoPopup.cs#L102)<br>UpdateResources | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_enterLabel.text = args.EntryLabel</code> | [DistrictInfoPopup.cs:53:13](../X-Idle/Assets/Scripts/UI/Popup/Info/DistrictInfoPopup.cs#L53)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_plotCounts[i].text = args.PlotCounts[i].ToString()</code> | [DistrictInfoPopup.cs:58:17](../X-Idle/Assets/Scripts/UI/Popup/Info/DistrictInfoPopup.cs#L58)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |

### Навчання

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>m_title.text = lineBreak &lt; 0 ? text : text.Substring(0, lineBreak)</code> | [CityTutorialOverlay.cs:140:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorialOverlay.cs#L140)<br>RefreshCard | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_message.text = lineBreak &lt; 0 ? string.Empty : text.Substring(lineBreak + 1)</code> | [CityTutorialOverlay.cs:141:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorialOverlay.cs#L141)<br>RefreshCard | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>((TMP_Text)m_skip.targetGraphic).text = m_controller.ResolveText?.Invoke(action) ?? action</code> | [CityTutorialOverlay.cs:144:13](../X-Idle/Assets/Scripts/UI/Tutorial/CityTutorialOverlay.cs#L144)<br>RefreshCard | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |

### Переходи

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>m_message.text = args.Message</code> | [CurtainsPopup.cs:51:13](../X-Idle/Assets/Scripts/UI/Popup/Curtains/CurtainsPopup.cs#L51)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |

### Про гру

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>m_title.text = m_template.Title</code> | [AboutPopup.cs:31:13](../X-Idle/Assets/Scripts/UI/Popup/Info/AboutPopup.cs#L31)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_developerLabel.text = m_template.DeveloperLabel</code> | [AboutPopup.cs:35:13](../X-Idle/Assets/Scripts/UI/Popup/Info/AboutPopup.cs#L35)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_developer.text = m_template.Developer</code> | [AboutPopup.cs:36:13](../X-Idle/Assets/Scripts/UI/Popup/Info/AboutPopup.cs#L36)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_privacyPolicyLabel.text = m_template.PrivacyPolicyLabel</code> | [AboutPopup.cs:37:13](../X-Idle/Assets/Scripts/UI/Popup/Info/AboutPopup.cs#L37)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_supportLabel.text = m_template.SupportLabel</code> | [AboutPopup.cs:38:13](../X-Idle/Assets/Scripts/UI/Popup/Info/AboutPopup.cs#L38)<br>Show | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |

### Протокол відновлення

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>m_protocol.text = View.Protocol</code> | [RestorationHud.cs:126:13](../X-Idle/Assets/Scripts/UI/Controller/RestorationHud.cs#L126)<br>Refresh | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_action.text = View.Task</code> | [RestorationHud.cs:127:13](../X-Idle/Assets/Scripts/UI/Controller/RestorationHud.cs#L127)<br>Refresh | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_count.text = View.Count</code> | [RestorationHud.cs:128:13](../X-Idle/Assets/Scripts/UI/Controller/RestorationHud.cs#L128)<br>Refresh | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_button.text = caption</code> | [RestorationPopup.cs:217:13](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L217)<br>SetButtons | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_protocol.text = view.Protocol</code> | [RestorationPopup.cs:227:13](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L227)<br>Render | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_name.text = goal.Title</code> | [RestorationPopup.cs:228:13](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L228)<br>Render | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_reward.text = view.Reward</code> | [RestorationPopup.cs:229:13](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L229)<br>Render | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>m_hint.text = m_feedback ?? view.Hint</code> | [RestorationPopup.cs:242:17](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L242)<br>Render | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |
| <code>entry.Name.text = row.Name</code> | [RestorationPopup.cs:295:13](../X-Idle/Assets/Scripts/UI/Popup/Info/RestorationPopup.cs#L295)<br>Add | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |

### Роботи та черга

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>m_label.text = WorkDisplay.Clock(seconds)</code> | [WorkMarker.cs:206:21](../X-Idle/Assets/Scripts/UI/Controller/WorkMarker.cs#L206)<br>Update | Присвоєння під час показу або оновлення. Перевірити джерело даних перед прив’язкою статичного напису. |

## Поза основною грою · 15

### Журнал та архів

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>Marcus</code> | [DialoguePreview.cs:113:20](../X-Idle/Assets/Scripts/Data/Narrative/DialoguePreview.cs#L113)<br>CreatePilot | Ім’я або роль у демонстраційному наборі CreatePilot. Перевіряти окремо від основного каталогу. |
| <code>HQ Coordinator</code> | [DialoguePreview.cs:113:30](../X-Idle/Assets/Scripts/Data/Narrative/DialoguePreview.cs#L113)<br>CreatePilot | Ім’я або роль у демонстраційному наборі CreatePilot. Перевіряти окремо від основного каталогу. |
| <code>Tessa</code> | [DialoguePreview.cs:114:20](../X-Idle/Assets/Scripts/Data/Narrative/DialoguePreview.cs#L114)<br>CreatePilot | Ім’я або роль у демонстраційному наборі CreatePilot. Перевіряти окремо від основного каталогу. |
| <code>Power Technician</code> | [DialoguePreview.cs:114:29](../X-Idle/Assets/Scripts/Data/Narrative/DialoguePreview.cs#L114)<br>CreatePilot | Ім’я або роль у демонстраційному наборі CreatePilot. Перевіряти окремо від основного каталогу. |
| <code>Elias</code> | [DialoguePreview.cs:115:20](../X-Idle/Assets/Scripts/Data/Narrative/DialoguePreview.cs#L115)<br>CreatePilot | Ім’я або роль у демонстраційному наборі CreatePilot. Перевіряти окремо від основного каталогу. |
| <code>Water Station Operator</code> | [DialoguePreview.cs:115:29](../X-Idle/Assets/Scripts/Data/Narrative/DialoguePreview.cs#L115)<br>CreatePilot | Ім’я або роль у демонстраційному наборі CreatePilot. Перевіряти окремо від основного каталогу. |
| <code>Viktor</code> | [DialoguePreview.cs:116:20](../X-Idle/Assets/Scripts/Data/Narrative/DialoguePreview.cs#L116)<br>CreatePilot | Ім’я або роль у демонстраційному наборі CreatePilot. Перевіряти окремо від основного каталогу. |
| <code>Pathfinder</code> | [DialoguePreview.cs:116:30](../X-Idle/Assets/Scripts/Data/Narrative/DialoguePreview.cs#L116)<br>CreatePilot | Ім’я або роль у демонстраційному наборі CreatePilot. Перевіряти окремо від основного каталогу. |

### Навчання

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>Next</code> | Пакет game-tutorial · TutorialOverlay.cs:24<br>m_nextLabel | Початкова кнопка стандартного компонента зовнішнього пакета. Гра використовує власний CityTutorialOverlay. |
| <code>Skip tutorial</code> | Пакет game-tutorial · TutorialOverlay.cs:26<br>m_skipLabel | Початкова кнопка стандартного компонента зовнішнього пакета. Гра використовує власний CityTutorialOverlay. |

### Роботи та черга

| Значення або вираз | Місце | Коли використовується |
|---|---|---|
| <code>0s</code> | [DataUtility.cs:499:24](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L499)<br>SecondsToTime | Рядки тривалості SecondsToTime. У коді гри прямих викликів методу не знайдено. |
| <code>$&quot;{days}d {hours}h&quot;</code> | [DataUtility.cs:511:24](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L511)<br>SecondsToTime | Рядки тривалості SecondsToTime. У коді гри прямих викликів методу не знайдено. |
| <code>$&quot;{hours}h {minutes}m&quot;</code> | [DataUtility.cs:514:24](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L514)<br>SecondsToTime | Рядки тривалості SecondsToTime. У коді гри прямих викликів методу не знайдено. |
| <code>$&quot;{minutes}m {seconds}s&quot;</code> | [DataUtility.cs:517:24](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L517)<br>SecondsToTime | Рядки тривалості SecondsToTime. У коді гри прямих викликів методу не знайдено. |
| <code>$&quot;{seconds}s&quot;</code> | [DataUtility.cs:519:20](../X-Idle/Assets/Scripts/Data/Utility/DataUtility.cs#L519)<br>SecondsToTime | Рядки тривалості SecondsToTime. У коді гри прямих викликів методу не знайдено. |
