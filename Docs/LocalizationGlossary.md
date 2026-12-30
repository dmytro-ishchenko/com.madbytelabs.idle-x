# AFTER · Український глосарій

У таблицях нижче наведено точні підписи з гри. У реченнях відмінюйте назви відповідно до контексту. Для кнопок у підказках відтворюйте напис дослівно й беріть його в лапки «…». Розташування таблиць, ключі та роботу з менеджером описано в [інструкції з локалізації](LocalizationTables.md).

## Будівлі й ресурси

**Штаб** — одна й та сама будівля на мапі, у вимогах до районів, навчанні та репліках Маркуса. Англійські Main Building, HQ та Headquarters мають спільний відповідник. Технічний ідентифікатор `BuildingType.MainBuilding` зберігається.

**Склад** — будівля на ділянці. **Сховище** — місце, де зберігаються ресурси міста. **Місткість** визначає, скільки ресурсу там поміститься, **запас** показує, скільки вже є. У підказці можна написати «Збудуйте склад, щоб збільшити місткість сховища».

| Англійською | Українською | Ключ |
|---|---|---|
| Main Building / HQ / Headquarters | Штаб | `Buildings.main_building.name` |
| Energy Farm | Енергоферма | `Buildings.energy_farm.name` |
| Scrap Yard | Звалище | `Buildings.scrap_yard.name` |
| Warehouse | Склад | `Buildings.warehouse.name` |
| Water Extractor | Водозабір | `Buildings.water_extractor.name` |
| Greenhouse | Теплиця | `Buildings.greenhouse.name` |
| Workshop | Майстерня | `Buildings.workshop.name` |
| Radio Tower | Радіовежа | `Buildings.radio_tower.name` |
| Destroyed Building | Зруйнована будівля | `Buildings.destroyed_building.name` |

У назвах ресурсів зберігайте терміни інтерфейсу. У розмові Мара може сказати «брухт», а Тесса — «струм». На кнопках і в переліках залишайте «Металобрухт» і «Енергія».

| Англійською | Українською | Ключ |
|---|---|---|
| Energy | Енергія | `Resources.energy.name` |
| Scrap | Металобрухт | `Resources.scrap.name` |
| Food | Їжа | `Resources.food.name` |
| Water | Вода | `Resources.water.name` |
| Data | Дані | `Resources.data.name` |
| Parts | Деталі | `Resources.parts.name` |
| Production | Виробництво | `Common.production` |
| Use | Споживання | `Resources.use` |
| Storage | Сховище | `Common.storage` |
| Stored / Capacity | Запас / Місткість | `Resources.balance.stock` |
| Production bonus | Бонус до виробництва | `Common.production_bonus` |
| Storage bonus | Бонус до місткості | `Common.storage_bonus` |

## Райони та об’єкти

Назви районів пишіть з великої літери. Використовуйте «у Центрі міста», «до Центру міста», «у Промзоні», «до Промзони». Слова «центр міста» з малої літери доречні, коли йдеться лише про місце. У назві кільця `B` — латинська літера, як у вихідних даних.

| Англійською | Українською | Ключ |
|---|---|---|
| City Core | Центр міста | `Districts.city_core.name` |
| Ironworks | Промзона | `Districts.ironworks.name` |
| Northpoint | Нортпойнт | `Districts.northpoint.name` |
| Old Town | Старе місто | `Districts.old_town.name` |
| Crossroads | Перехрестя | `Districts.crossroads.name` |
| Westgate | Західна брама | `Districts.westgate.name` |
| Riverside | Набережна | `Districts.riverside.name` |
| Ashfield | Ешфілд | `Districts.ashfield.name` |
| Ironworks Data Gate | Шлюз даних у Промзоні | `Restoration.gate` |
| Inner Ring B | Внутрішнє кільце B | `Restoration.ring` |

## Дії, будівництво й черга

Звертайтеся до гравця на «ви» з малої літери. На кнопці вживайте інфінітив «Збудувати», в інструкції — «Натисніть “Збудувати”» або «Збудуйте склад». Коли потрібно вибрати об’єкт зі списку, пишіть «Виберіть». Для підтвердження називайте саме дію, наприклад «Так, скасувати» для скасування замовлення.

| Англійською | Українською | Ключ |
|---|---|---|
| Cancel | Скасувати | `Common.cancel` |
| Continue | Продовжити | `Common.continue` |
| Close | Закрити | `Common.close` |
| Go | Перейти | `Common.go` |
| Back | Назад | `Common.back` |
| Next | Далі | `Common.next` |
| Build | Збудувати | `Construction.build` |
| Upgrade | Покращити | `Common.upgrade` |
| Dismantle | Знести | `Common.dismantle` |
| Clear rubble | Розчистити завали | `Common.clear` |
| Unlock | Розблокувати | `Construction.unlock` |
| Enter district | Увійти в район | `Districts.enter` |
| Confirm cancel | Так, скасувати | `Construction.confirm_cancel` |
| Skip tutorial | Пропустити навчання | `Tutorial.skip` |
| Got it | Зрозуміло | `Tutorial.understood` |

**Ділянка** — місце для будівництва. **Завали** розчищають, а **будівлю** зносять. Розрізняйте стани Locked і Blocked, оскільки гравець бачить для них різні пояснення.

**Замовлення** чекає в черзі, **роботу** виконує бригада. Спільні бригади й черга обслуговують обидва райони. Ресурси списуються, коли бригада починає роботу. Місце в черзі й вільна бригада — різні умови.

| Англійською | Українською | Ключ |
|---|---|---|
| Locked | Заблоковано | `Common.locked` |
| Blocked | Перекрито | `Common.blocked` |
| Open | Відкрито | `Common.open` |
| Available | Доступно | `Common.available` |
| Occupied | Зайнято | `Common.occupied` |
| Unavailable | Недоступно | `Common.unavailable` |
| REQUIREMENTS | ВИМОГИ | `Construction.requirements` |
| Cost | Вартість | `Construction.cost` |
| Free | Безкоштовно | `Construction.free` |
| Build time | Час будівництва | `Construction.build_time` |
| Upgrade time | Час покращення | `Construction.upgrade_time` |
| CREWS    {0}/{1} | БРИГАДИ    {0}/{1} | `Construction.crews` |
| WAITING    {0}/{1} | У ЧЕРЗІ    {0}/{1} | `Construction.waiting` |
| View work queue | Переглянути чергу | `Restoration.view_queue` |
| Crews busy | Бригади зайняті | `Restoration.busy` |
| In progress | У роботі | `Restoration.progress` |

## Протокол відновлення

Гравець виконує **завдання**, перевіряє **поставку**, доставляє **припаси** й отримує **нагороду**. Частковий внесок зберігається. Нагорода за поставку доступна після доставки всіх потрібних припасів. Описи завдань формулюйте як інструкції, а в полі нагороди називайте результат.

| Англійською | Українською | Ключ |
|---|---|---|
| Review delivery | Переглянути поставку | `Restoration.delivery.review` |
| Deliver supplies | Доставити припаси | `Restoration.delivery.full` |
| Contribute supplies | Доставити частину | `Restoration.delivery.partial` |
| Deliver | Доставити | `Restoration.delivery.deliver` |
| Contribute | Зробити внесок | `Restoration.delivery.contribute` |
| REWARD | НАГОРОДА | `Restoration.reward.title` |
| DELIVERY | ПОСТАВКА | `Restoration.delivery.title` |
| SEND SUPPLIES | ВІДПРАВИТИ ПРИПАСИ | `Restoration.delivery.send` |
| REMAINING STOCK | ЗАЛИШОК ЗАПАСІВ | `Restoration.delivery.remaining` |
| Headquarters restored | Штаб відновлено | `Restoration.headquarters` |

### Назви завдань у порядку проходження

| Англійською | Українською | Ключ |
|---|---|---|
| Emergency Power | Аварійне живлення | `Restoration.objective.goal_1` |
| Basic Infrastructure | Базова інфраструктура | `Restoration.objective.goal_2` |
| Sustainable Settlement | Самодостатнє поселення | `Restoration.objective.goal_3` |
| Industrial Recovery | Відновлення промисловості | `Restoration.objective.goal_4` |
| Communication Network | Мережа зв’язку | `Restoration.objective.goal_5` |
| Resource Independence | Ресурсна незалежність | `Restoration.objective.goal_6` |
| District Restoration | Реконструкція районів | `Restoration.objective.goal_7` |
| Autonomous City | Автономне місто | `Restoration.objective.goal_8` |
| Regional Stabilization | Стабілізація регіону | `Restoration.objective.goal_9` |
| Restoration Protocol | Протокол відновлення | `Restoration.objective.goal_10` |

## Меню та журнал

**Журнал** містить повідомлення персонажів. **Архів міста** збирає сюжетні записи відновлення. Непрочитаний запис залишається таким, доки гравець не побачить повну репліку або не відкриє її в журналі.

| Англійською | Українською | Ключ |
|---|---|---|
| City Map | Мапа міста | `Hud.menu.city_map` |
| City Info | Про місто | `Hud.menu.city_info` |
| Settings | Налаштування | `Hud.menu.settings` |
| About | Про гру | `Hud.menu.about` |
| Balance | Баланс | `Hud.menu.balance` |
| Buildings | Будівлі | `Hud.menu.buildings` |
| JOURNAL | ЖУРНАЛ | `Journal.title` |
| All speakers | Усі персонажі | `Journal.all` |
| SPEAKERS | ПЕРСОНАЖІ | `Journal.speakers` |
| Back to journal | До журналу | `Journal.back` |
| Archive | Архів | `Common.archive` |
| CITY ARCHIVE | АРХІВ МІСТА | `Common.archive_title` |
| Back to archive | До архіву | `Journal.back_archive` |
| OFFLINE REPORT | ЗВІТ ЗА ЧАС ВІДСУТНОСТІ | `Offline.title` |
| Reset Progress | Скинути прогрес | `Settings.reset_progress` |
| Language | Мова | `Settings.language` |

## Персонажі

У репліці до однієї людини природне «ти». Якщо персонаж звертається до бригади, вживайте множину. Стежте за родом дієслів від першої особи. Де можливо, уникайте припущень про стать гравця. Для порівняння з англійськими ролями див. [опис персонажів](NarrativeCast.md).

| ID | Ім’я | Роль | На що звернути увагу |
|---|---|---|---|
| `speaker.marcus` | Marcus → Маркус | HQ coordinator → Координатор штабу | Планує роботи, говорить про мапи та потреби кварталів. |
| `speaker.nora` | Nora → Нора | Supply runner → Постачальниця | Організовує поставки, рахує пакунки та облаштовує склад. |
| `speaker.tessa` | Tessa → Тесса | Power technician → Енергетикиня | Перевіряє панелі, проводку й покази приладів. |
| `speaker.ruth` | Ruth → Рут | Grower → Городниця | Дбає про грядки, насіння та врожай. |
| `speaker.iris` | Iris → Айріс | Radio operator → Радистка | Розрізняє сигнали й завади, відділяє почуте від здогадів. |
| `speaker.mara` | Mara → Мара | Scavenger → Збирачка брухту | Сортує металобрухт, шукає придатні деталі. |
| `speaker.elias` | Elias → Еліас | Water station operator → Оператор водозабору | Обслуговує насос і дбає про людей у черзі по воду. |
| `speaker.arthur` | Arthur → Артур | Mechanic → Механік | Говорить про верстак, інструменти й припасування деталей. |
| `speaker.viktor` | Viktor → Віктор | Pathfinder → Провідник | Показує шлях після розчищення завалів у будь-якому районі. |

## Числа й параметри

- Пишіть «1,5 тис.», «1 млн», «1 234,56». Для розділення розрядів і перед скороченням великого числа використовуйте нерозривний пробіл.
- У `Common.resource_amount` значення `{0}` означає кількість, а `{1}` — назву ресурсу. Український запис «Металобрухт × 25» дає змогу лишити назву ресурсу в називному відмінку.
- `{cost}` містить готову кількість із назвою ресурсу. `{building}` містить назву будівлі. Переносьте параметр цілком, разом із відповідними тегами підсвічування.
- Перевіряйте форми «1 бригада», «2 бригади», «5 бригад», «11 бригад», «21 бригада», «22 бригади». У Smart Strings збережіть усі форми, зокрема для дробових значень.
- У діалогах і підказках використовуйте український апостроф «’», лапки «…» та тире з пробілами. Для внутрішніх лапок використовуйте “…”.

## Перевірка змін

Після зміни назви звірте її з текстом підказок. Тест `TutorialLabelsMatchTheirTargets` у [GameDataLocalizationTests](../X-Idle/Assets/AfterAutomationTests/PlayMode/GameDataLocalizationTests.cs) порівнює написи у двох мовах. Для нових символів перевірте [шрифти](../X-Idle/Assets/AfterAutomationTests/PlayMode/GameFontTests.cs). У менеджері `Translated` означає, що переклад підготовлено. Статус `Approved` залишено для окремого затвердження.
