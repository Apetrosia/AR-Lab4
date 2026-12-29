# Подсказки по проекту AR «Расклады таро»

Краткая шпаргалка: какие скрипты есть, что делают, на что навешаны и что в них интересного.

## Общая схема

- **Сцена 1 — `Assets/Scenes/CameraScene.unity`** (AR-режим, первая в Build Settings).
  - `LayoutSystem` — объект с двумя компонентами: `LayoutHud` + `DeckSelectionManager`.
  - `LayoutCanvas` — Canvas с `DeckHeader` (Title / Content), `MyLayoutsButton`, `SaveButton` (изначально выключена), `Toast` (выключен).
  - `ARTrackedImageManager` — библиотека `ArcanaLibrary.asset`, префаб `BuffDoge PREFAB.prefab`, максимум 6 движущихся изображений.
- **Сцена 2 — `Assets/Scenes/MyLayouts.unity`** (список сохранённых раскладов, вторая в Build Settings).
  - `LayoutsScreen` с `LayoutsListScreen`.
  - `LayoutsCanvas` → `Header` (BackButton), `Viewport` (ScrollRect + RectMask2D) → `Content` (VerticalLayoutGroup + ContentSizeFitter), `Empty`.
  - Строки создаются из префаба `Assets/UI/LayoutRow.prefab`.
- **`Assets/Pics and models/BuffDoge PREFAB.prefab`** — префаб распознанной картинки: модель, `HideWhenLost`, `ImageNameLabel`, отключённый `TapToScale`.
- Расклады хранятся в JSON: `Application.persistentDataPath/layouts.json`.
- UI — настоящие Canvas/префабы в сценах, спрайты — PNG в `Assets/UI/Sprites/`.

---

## Свои скрипты (`Assets/Scripts`)

### `ImageNameLabel.cs`
- **Что делает:** создаёт в рантайме 3D-текст (`TextMeshPro`) над моделью распознанной картинки, показывает имя карты; текст всегда повёрнут к камере (billboard), не сжимается/не растёт при изменении масштаба модели (`TapToScale`), у него есть контур для читаемости, а также `BoxCollider` по размеру текста, чтобы по лейблу можно было тапнуть.
- **Навешан на:** корень `BuffDoge PREFAB.prefab` (вместе с моделью и `HideWhenLost`).
- **Как работает:**
  - `Awake`: находит `ARTrackedImage` в родителе, коллайдер модели и рендереры; вызывает `CreateLabel()`.
  - `CreateLabel`: создаёт дочерний объект `ImageNameLabel`, `TextMeshPro` (NoWrap, Overflow, шрифт по умолчанию, если не задан), `BoxCollider`; контур включается через `label.fontMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline)`.
  - `LateUpdate`: обновляет текст каждый кадр (имя может появиться не сразу), скрывает лейбл, если картинка не `Tracking` или нет модели. Позиционирует текст по центру над верхней границей модели (`bounds.max.y + gap`), масштабирует так, чтобы мировой размер текста оставался постоянным, компенсируя `lossyScale` родителя (`localTextHeight` из `GetPreferredValues`), разворачивает к камере через `Quaternion.LookRotation(position - camera.pos, up)` и пересчитывает `BoxCollider` по `label.bounds`.
- **Интересное:**
  - имя берётся через `TrackedImageName.Get`, если карта перевёрнута (`TrackedImagePose.IsReversed`) — к имени добавляется минус: `-Arcana_4`.
  - размеры задаются долями от высоты модели: `heightFraction = 0.15` (отступ), `textHeightFraction = 0.25` (высота текста).
  - настраиваемые поля: `heightFraction`, `textHeightFraction`, `textColor`, `outlineColor`, `outlineWidth`.
  - `[DisallowMultipleComponent]`.
  - коллайдер лейбла — обычный (не trigger) BoxCollider, чтобы `Physics.RaycastAll` в `DeckSelectionManager` его ловил.
  - границы модели берутся из включённых рендереров, а если их нет — из `BoxCollider` модели.

### `HideWhenLost.cs`
- **Что делает:** прячет дочернюю модель (`model.SetActive(...)`) при потере трекинга картинки (`trackingState != Tracking`), а при возврате трекинга показывает обратно.
- **Навешан на:** корень `BuffDoge PREFAB.prefab`, поле `model` указывает на дочерний объект с моделью.
- **Интересное:** `trackedImage` ищется в `Awake` через `GetComponentInParent<ARTrackedImage>()`; `Update` каждый кадр синхронизирует активность модели с состоянием трекинга.

### `TrackedImageName.cs`
- **Что делает:** статический хелпер `TrackedImageName.Get(ARTrackedImage)` — единая точка получения имени картинки.
- **На что навешан:** ни на что (статический класс, вызывается из `ImageNameLabel` и `DeckSelectionManager`).
- **Интересное:** порядок получения имени: `referenceImage.name` → `referenceImage.texture.name` → пустая строка. Никакого хардкода имён — новые картинки в Reference Image Library подхватываются автоматически.

### `TrackedImagePose.cs`
- **Что делает:** статический хелпер `TrackedImagePose.IsReversed(ARTrackedImage, Camera)` — определяет, лежит ли карта «вверх ногами» относительно текущего положения камеры/телефона.
- **На что навешан:** ни на что; вызывается из `ImageNameLabel` и `DeckSelectionManager`.
- **Как работает:**
  - у `ARTrackedImage`: `transform.up` — нормаль к плоскости карты, `transform.forward` — «верх» самой картинки;
  - `camera.transform.up` проецируется на плоскость карты (`Vector3.ProjectOnPlane`); если проекция вырождена (камера смотрит строго вдоль нормали) — берётся мировой `Vector3.up`;
  - если `Dot(transform.forward, projected) < -0.1f` — карта перевёрнута. Порог `-0.1` — небольшой гистерезис против дрожания.
- **Интересное:** ориентация считается относительно камеры, а не гравитации — для карт на столе это то, что видит пользователь. Если перевернуть сам телефон, «прямая» карта тоже будет считаться перевёрнутой.

### `TipeToScale.cs` (класс `TapToScale`) — НЕ ИСПОЛЬЗУЕТСЯ
- **Что делает:** старый тап-скейл: по тапу по объекту переключает `localScale` между `smallScale` (2) и `bigScale` (3).
- **Навешан на:** `BuffDoge PREFAB.prefab`, но **компонент выключен** (`m_Enabled: 0`) — тап теперь обрабатывает `DeckSelectionManager`.
- **Интересное:** имя файла `TipeToScale.cs` не совпадает с классом `TapToScale` (для Unity это ок, т.к. на компонент ссылаются по guid). Использует устаревший `FindFirstObjectByType<Camera>()` (варнинг CS0618). Можно удалить: убрать компонент `fileID: 4229902406031047715` из префаба и сам файл с `.meta`.

### `UI/UIBuilder.cs`
- **Что делает:** общие статические хелперы UI. После переноса всего UI в сцены/префабы здесь остались только:
  - `EnsureEventSystem()` — создаёт `EventSystem` с `InputSystemUIInputModule` (или `StandaloneInputModule`, если Input System выключен), если его нет;
  - `IsPointerOverUI(Vector2 screenPosition)` — проверяет через `EventSystem.RaycastAll`, попал ли тап в UI;
  - константа `ReferenceResolution = (1080, 1920)`.
- **На что навешан:** ни на что (статический класс); вызывается из `LayoutHud`, `LayoutsListScreen`, `DeckSelectionManager`.
- **Интересное:** UI специально не генерируется кодом — редактируется в сценах/префабе; `IsPointerOverUI` не даёт выделять карты «сквозь» интерфейс.

---

## Скрипты раскладов (`Assets/Scripts/Layouts`)

### `DeckSelectionManager.cs`
- **Что делает:** управляет текущим раскладом: добавляет/убирает карты по тапу, обновляет перевёрнутость уже выбранных карт, сообщает об изменениях.
- **Навешан на:** `LayoutSystem` в `CameraScene.unity` (вместе с `LayoutHud`).
- **Как работает:**
  - `SelectedCard { Name, Reversed }` — `DisplayName`: `Reversed ? "-" + Name : Name`;
  - `Toggle(name, reversed)`: если карта с таким именем уже есть — убирает её (повторный тап), иначе добавляет; сравнивает по имени без учёта минуса;
  - `Update`:
    - `EnsureCamera()` — ищет `Camera.main`, иначе `FindAnyObjectByType<Camera>()`;
    - `UpdateSelectedOrientations()` — каждый кадр перебирает активные `ARTrackedImage` (`FindObjectsByType<ARTrackedImage>`), для уже выбранных карт обновляет флаг через `TrackedImagePose.IsReversed`; если карту повернули — минус в списке пропадает/появляется (`SetReversed` → `SelectionChanged`);
    - обработка тапа (Input System: `Touchscreen` / `Mouse`, иначе старый `Input`) → если не над UI → `Physics.RaycastAll(ray, rayDistance)`, сортировка по дистанции → первый `ARTrackedImage` в родителе коллайдера в состоянии `Tracking`/`Limited` → имя через `TrackedImageName.Get`, перевёрнутость **в момент тапа** через `TrackedImagePose.IsReversed`, затем `Toggle`.
- **Интересное:**
  - `rayDistance = 25` м (настраивается в инспекторе);
  - singleton `Instance`, событие `SelectionChanged`, свойства `SelectedCards`, `Count`, `HasSelection`, методы `IsSelected`, `Clear`;
  - тап по лейблу тоже работает, потому что `ImageNameLabel` создаёт `BoxCollider` на тексте, а `GetComponentInParent<ARTrackedImage>()` находит карту;
  - используется полное имя `UnityEngine.TouchPhase.Began`, чтобы не конфликтовать с `UnityEngine.InputSystem.TouchPhase`.

### `LayoutHud.cs`
- **Что делает:** обновляет AR HUD (верхний левый хедер): заголовок «Расклад (N)», список выбранных карт, высоту панели, кнопку «Сохранить» (видна при 1+ карте), тост «Расклад сохранён» (2 сек), переход в сцену «Мои расклады».
- **Навешан на:** `LayoutSystem` в `CameraScene.unity`.
- **Ссылки в инспекторе:** `headerPanel`, `headerTitle`, `headerContent`, `saveButton`, `myLayoutsButton`, `toast`; `layoutsSceneName = "MyLayouts"`.
- **Интересное:**
  - в `Start` подписывается на `selection.SelectionChanged`; если `DeckSelectionManager` не найден — добавляет его на себя;
  - размер хедера: `headerWidth = 480`, `headerBaseHeight = 116`, `headerLineHeight = 46`; высота = `base + count * lineHeight`, `headerContent.sizeDelta = (-56, contentHeight)`;
  - пустое состояние: заголовок просто «Расклад», `headerContent.text = string.Empty`;
  - `SaveLayout()`: собирает `DisplayName` выбранных карт (с минусом для перевёрнутых), `LayoutStorage.Add(cards)`, `selection.Clear()`, показывает тост;
  - `OpenLayoutsScene()`: проверяет `Application.CanStreamedLevelBeLoaded("MyLayouts")` и грузит сцену.

### `LayoutStorage.cs`
- **Что делает:** чтение/запись раскладов в JSON (`persistentDataPath/layouts.json`). Чистый статический класс, ни на что не навешан.
- **Классы-данные:**
  - `CardLayout { string savedAt; List<string> cards }`;
  - `LayoutBook { List<CardLayout> layouts }`.
- **Методы:** `Load()`, `Add(IEnumerable<string>)`, `RemoveAt(int)`, `GetFolderPath()`, `FilePath`, `FileName = "layouts.json"`.
- **Интересное:**
  - `Load()` устойчив к отсутствию файла, пустому/битому JSON, `null`-элементам (чистит `RemoveAll`), `null`-спискам карт;
  - `Add` ставит дату `yyyy-MM-dd HH:mm:ss`, дописывает в конец и перезаписывает файл с отступами (`JsonUtility.ToJson(book, true)`);
  - при ошибках пишет `Debug.LogWarning/LogError`, не роняя приложение;
  - карты хранятся строками как есть, с минусом у перевёрнутых (`-Arcana_4`).

### `LayoutsListScreen.cs`
- **Что делает:** экран «Мои расклады»: строит список из сохранённых раскладов, удаляет их, обрабатывает кнопку «Назад», при необходимости создаёт камеру.
- **Навешан на:** `LayoutsScreen` в `MyLayouts.unity`.
- **Ссылки:** `backButton`, `content`, `emptyText`, `rowTemplate` (префаб `LayoutRow`), `arSceneName = "CameraScene"`.
- **Интересное:**
  - `Start`: `EnsureCamera()` (если в сцене нет `MainCamera`, создаёт ортографическую камеру с фоном `(0.07, 0.05, 0.11)`), `UIBuilder.EnsureEventSystem()`, подписка на кнопку «Назад», `Refresh()`;
  - `Refresh()`: удаляет старые строки (сначала `SetParent(null)`, потом `Destroy` — чтобы `VerticalLayoutGroup` не ругался), грузит `LayoutStorage.Load()`, показывает/прячет `emptyText`, инстанцирует `rowTemplate` и вызывает `LayoutRowView.Setup(i + 1, layout, () => DeleteLayout(i))`;
  - `DeleteLayout(index)` → `LayoutStorage.RemoveAt(index)` → `Refresh()`;
  - `GoBack()`: если сцена `arSceneName` есть в Build Settings — грузит её; иначе (например, сцену переименовали) пишет warning и грузит первую сцену из Build Settings (`SceneManager.LoadScene(0)`).

### `LayoutRowView.cs`
- **Что делает:** одна строка списка раскладов: «Расклад N», список карт (каждая с новой строки), дата, кнопка удаления с колбэком.
- **Навешан на:** корень `Assets/UI/LayoutRow.prefab`.
- **Ссылки:** `titleText`, `cardsText`, `dateText`, `deleteButton`, `cardsLayoutElement` (LayoutElement у текста карт), `fallbackMeasureWidth = 700`, `minCardsHeight = 44`.
- **Интересное:**
  - высота строки не фиксирована: у корня нет `ContentSizeFitter`, зато родительский `VerticalLayoutGroup` в `MyLayouts.unity` (childControlHeight = 1) сам берёт preferred height строки, а её задаёт `HorizontalLayoutGroup` строки по содержимому `Info`;
  - высота текста карт считается вручную: `cardsText.GetPreferredValues(currentCards, width, 100000f).y` и пишется в `cardsLayoutElement.preferredHeight` (не меньше `minCardsHeight`), что вызывает пересборку layout;
  - в `LateUpdate` измеряется реальная ширина `cardsText.rectTransform.rect.width`; при её изменении (другой экран/поворот) высота пересчитывается — строки не обрезаются и нет лишнего воздуха;
  - кнопка удаления в префабе вне layout (`m_IgnoreLayout = 1`), прибита к правому краю и центрируется по вертикали; спрайты — `NeonCircle.png` (заливка), `CircleGlow.png` (свечение), `TrashIcon.png` (иконка), размер кнопки 76×76;
  - `Setup` перевешивает `deleteButton.onClick` через `RemoveAllListeners()` + `AddListener`, чтобы не было дублей.

---

## Как всё связано по сценам/префабам

- **`CameraScene.unity`**: `LayoutSystem` (`LayoutHud` + `DeckSelectionManager`) → ссылки на объекты Canvas `LayoutCanvas`; `ARTrackedImageManager` → `ArcanaLibrary.asset` + `BuffDoge PREFAB.prefab`.
- **`MyLayouts.unity`**: `LayoutsScreen` (`LayoutsListScreen`) → `BackButton`, `Content`, `Empty`, `LayoutRow.prefab`.
- **`LayoutRow.prefab`**: `LayoutRowView` + `HorizontalLayoutGroup` (padding L32/R116/T24/B24) + `Info` (VerticalLayoutGroup) с `Title` / `Cards` (LayoutElement) / `Date`; `DeleteButton` (вне layout, справа по центру) с `Glow` / `Background` (Button) / `TrashIcon`.
- **`BuffDoge PREFAB.prefab`**: `ARTrackedImage`-префаб с моделью, `HideWhenLost`, `ImageNameLabel`; `TapToScale` отключён.

## Полезные мелочи / грабли

- **Имена карт** берутся только из `referenceImage.name`: `cat`, `Arcana_0..Arcana_4`. Новые картинки не требуют правок кода.
- **Проблема «Arcana_4 распознаётся как cat»** — не код, а низкое качество маркеров для ARCore: `arcoreimg eval-img` даёт оценки cat 0, Arcana_0 0, Arcana_1 20, Arcana_2 10, Arcana_3 0, Arcana_4 5 (нужно ≥75). Нужны уникальные высококонтрастные текстуры/фон и проверка `arcoreimg eval-img` перед печатью.
  - `arcoreimg.exe`: `Library/PackageCache/com.unity.xr.arcore@.../Tools~/Windows/arcoreimg.exe`.
- **Перевёрнутость** определяется в момент тапа и затем автоматически обновляется, пока карта отслеживается; в лейбле и в раскладе отображается как `-ИмяКарты`, в JSON сохраняется с минусом.
- **Вертикальный список карт** в строке расклада — через `"\n"`, высота панели растёт по числу карт.
- **Кнопка «Назад»** в `MyLayouts` загружает `CameraScene` (имя сцены в `LayoutsListScreen.arSceneName`), с фолбэком на первую сцену из Build Settings.
- **Тост** «Расклад сохранён» висит 2 секунды.
- **Файл раскладов**: `Application.persistentDataPath/layouts.json` (на Android — внутри `Android/data/<package>/files/`).
- **Компиляция без Unity**: можно проверять через `dotnet`-проект со ссылками на Unity DLL и `Library/ScriptAssemblies`; сейчас единственный варнинг — устаревший `FindFirstObjectByType` в `TipeToScale.cs`.
- **Batch-запуск Unity** с открытым редактором невозможен (конфликт по проекту) — после ручных правок сцен/префабов лучше переоткрывать сцену в редакторе (Reload Scene), чтобы подтянуть YAML-изменения.

---

## Как определяется ориентация карты (перевёрнута или нет)

За это отвечает статический класс **`TrackedImagePose`** в `Assets/Scripts/TrackedImagePose.cs`, метод:

```csharp
public static bool IsReversed(ARTrackedImage image, Camera camera)
```

Он возвращает `true`, если карта в момент вызова лежит «вверх ногами» относительно камеры/экрана.

### Почему так работает

1. **Оси `ARTrackedImage`.** ARFoundation ориентирует объект распознанной картинки так, что:
   - `image.transform.up` (локальная `+Y`) — нормаль к плоскости карты (смотрит «из карты» в сторону зрителя);
   - `image.transform.forward` (локальная `+Z`) — направление «вверх» самой картинки (от нижнего края маркера к верхнему).

2. **«Верх» для зрителя.** Берётся `camera.transform.up` — направление «вверх экрана» в мире — и проецируется на плоскость карты:
   ```csharp
   Vector3 projected = Vector3.ProjectOnPlane(referenceUp, normal);
   ```
   Получается вектор в плоскости карты, соответствующий верху экрана. Если камера смотрит строго вдоль нормали и проекция вырождается (`sqrMagnitude < 0.0001f`), в качестве запасного направления берётся мировой `Vector3.up`; если и он параллелен нормали — метод возвращает `false`.

3. **Сравнение.** Нормированный `projected` сравнивается с «верхом» карты через скалярное произведение:
   ```csharp
   return Vector3.Dot(imageTransform.forward, projected.normalized) < -0.1f;
   ```
   - `Dot ≈ +1` — верх карты совпадает с верхом экрана → карта лежит прямо (`false`);
   - `Dot ≈ -1` — верх карты направлен вниз экрана → карта перевёрнута (`true`);
   - порог `-0.1` вместо `0` — небольшой гистерезис, чтобы карта, лежащая почти боком/плашмя, не мигала между состояниями.

### Где используется

- **`ImageNameLabel.GetDisplayName()`** (в `LateUpdate`, каждый кадр): если `IsReversed(trackedImage, arCamera)` → в лейбле над моделью показывается `-Arcana_4`, иначе `Arcana_4`. При повороте карты лейбл обновляется сам.
- **`DeckSelectionManager`**:
  - при тапе по карте/лейблу (`Update` → `RaycastHit`) перевёрнутость вычисляется **в момент тапа**: `Toggle(name, TrackedImagePose.IsReversed(trackedImage, arCamera))`;
  - в `UpdateSelectedOrientations()` каждый кадр перебираются активные `ARTrackedImage`; для уже выбранных карт флаг обновляется через `SetReversed` — если карту повернули, минус в списке «Расклад» исчезает или появляется (`SelectedCard.DisplayName` → `Reversed ? "-" + Name : Name`), и это же уходит в JSON при сохранении.
  - повторный тап по той же карте снимает выделение независимо от её текущей ориентации (поиск по имени без минуса).

### Ограничения

- Ориентация считается относительно **камеры**, а не гравитации/мировых осей: для карт на столе это то, что реально видит пользователь, но если перевернуть сам телефон, «прямая» карта тоже будет считаться перевёрнутой.
- Пока карта не в состоянии `Tracking`/`Limited`, ориентация не обновляется, а лейбл скрыт (`HideWhenLost` прячет модель).
