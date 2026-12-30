# AFTER · Таблиці локалізації

Таблиці лежать у [Assets/Localization](../X-Idle/Assets/Localization). Відкрити редактор можна через **Tools → Mad Byte Labs → Localization Manager**. Вихідна й резервна мова — англійська (`en`), друга мова — українська (`uk`).

## Де створювати ключ

| Колекція | Призначення | Приклад ключа |
|---|---|---|
| Common | Спільні дії з однаковим змістом | `Common.cancel` |
| Hud | Головне меню, верхня панель та навігація | `Hud.menu.city_map` |
| Settings | Налаштування звуку, мови й прогресу | `Settings.sound_effects` |
| Buildings | Назви, короткі й повні описи будівель | `Buildings.energy_farm.name` |
| Resources | Назви й описи ресурсів, показники виробництва | `Resources.energy.name` |
| Districts | Назви районів, описи й умови доступу | `Districts.city_core.name` |
| Construction | Будівництво, покращення, демонтаж, ділянки й черга | `Construction.build_time` |
| Restoration | Протокол, цілі, нагороди та поставки | `Restoration.protocol.progress` |
| Tutorial | Інструкції для кроків навчання та підказки | `Tutorial.storage.wait` |
| Notifications | Попередження й причини недоступності дій | `Notifications.requirements_not_met` |
| Offline | Звіт про зміни за час відсутності | `Offline.time_away` |
| Characters | Імена та ролі персонажів за ID | `Characters.speaker.marcus.role` |
| Dialogue | Основні й сюжетні репліки за ID | `Dialogue.dlg.hq.introduce.001` |
| Journal | Інтерфейс журналу, архіву й фільтрів | `Journal.message_count` |

Колекція `Resources` розташована в папці `ResourceNames`. Це дозволяє завантажувати її через той самий ReferencedAssetProvider, що й решту колекцій. Ім’я колекції в ключі залишається `Resources`.

## Правила для нових записів

- У вибраній колекції вводьте лише частину після першої крапки. Для `Buildings.energy_farm.name` це `energy_farm.name`. Нові сегменти записуйте в `snake_case`. Зберігайте регістр і всі сегменти наявних сюжетних ID, включно з нулями на початку.
- Уникайте конфліктів між ключем і групою. Наприклад, якщо існує `energy_farm.name`, ключ `energy_farm` не може бути окремим рядком.
- Зберігайте цілу фразу в одному записі. У контексті вказуйте ситуацію показу й значення параметрів. Для реплік заповнюйте поле Speaker ідентифікатором персонажа.
- Для Smart Strings зберігайте однакові параметри в обох мовах. У `Restoration.protocol.progress` аргументи 0 та 1 означають поточний і загальний номери цілей. У `Journal.message_count` аргумент 0 — кількість повідомлень. У `Tutorial.storage.wait` параметр `cost` містить суму з локалізованою назвою ресурсу, а в `Tutorial.rebuild` параметр `building` містить назву будівлі.
- Для кожного кроку навчання та додаткової підказки `Message` містить ключ заголовка (наприклад, `Tutorial.city.map`). Ключ інструкції має суфікс `_body` (`Tutorial.city.map_body`). Переноси рядків усередині інструкції можна змінювати. Ідентифікатори прогресу та версію сценарію зберігайте незалежно від перекладів. Варіанти підказок черги зі спільним ID мають окремі пари ключів.
- Зберігайте ключі та числові ID незалежно від перекладу. Для умов використовуйте типи, стан і числа. Зміна мови не повинна змінювати добір реплік, перебіг завдань або збережений прогрес.
- Після збереження менеджер оновлює [LocKeys.g.cs](../X-Idle/Assets/Localization/LocKeys.g.cs). Для звернення з окремої збірки C# додайте посилання на `After.Localization.Keys` і `MadByteLabs.Localization`. Згенеровані константи не редагуйте вручну.

## Перевірка

Запустіть **Validate** у менеджері та [GameLocalizationTests](../X-Idle/Assets/AfterAutomationTests/PlayMode/GameLocalizationTests.cs) у Play Mode. Перевірка таблиць охоплює ключі, які вже додано. Для перенесення решти написів використовуйте [аудит гри](LocalizationAudit.md).
