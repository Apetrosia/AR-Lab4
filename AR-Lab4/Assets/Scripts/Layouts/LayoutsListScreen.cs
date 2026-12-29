using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Сцена "Мои расклады": список сохранённых раскладов из JSON.
/// Canvas и элементы лежат в сцене MyLayouts, строки создаются из префаба LayoutRow.
/// </summary>
public class LayoutsListScreen : MonoBehaviour
{
    [Header("Ссылки на UI")]
    [SerializeField] private Button backButton;
    [SerializeField] private RectTransform content;
    [SerializeField] private TextMeshProUGUI emptyText;
    [SerializeField] private GameObject rowTemplate;

    [Header("Сцена")]
    [Tooltip("Сцена, в которую возвращает кнопка 'Назад'")]
    [SerializeField] private string arSceneName = "CameraScene";

    private void Start()
    {
        EnsureCamera();
        UIBuilder.EnsureEventSystem();

        if (backButton != null)
            backButton.onClick.AddListener(GoBack);

        Refresh();
    }

    private void EnsureCamera()
    {
        if (Camera.main != null) return;

        var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        go.tag = "MainCamera";

        var camera = go.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.07f, 0.05f, 0.11f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.transform.position = new Vector3(0f, 0f, -10f);
    }

    private void Refresh()
    {
        if (content == null) return;

        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Transform child = content.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }

        LayoutBook book = LayoutStorage.Load();
        bool hasLayouts = book.layouts.Count > 0;

        if (emptyText != null)
            emptyText.gameObject.SetActive(!hasLayouts);

        if (rowTemplate == null) return;

        for (int i = 0; i < book.layouts.Count; i++)
        {
            GameObject rowGo = Instantiate(rowTemplate, content);
            rowGo.name = $"Layout{i + 1}";

            var view = rowGo.GetComponent<LayoutRowView>();
            if (view == null) continue;

            int index = i;
            view.Setup(i + 1, book.layouts[i], () => DeleteLayout(index));
        }
    }

    private void DeleteLayout(int index)
    {
        if (LayoutStorage.RemoveAt(index))
            Refresh();
    }

    private void GoBack()
    {
        if (Application.CanStreamedLevelBeLoaded(arSceneName))
        {
            SceneManager.LoadScene(arSceneName);
            return;
        }

        // Страховка: если сцену переименовали — возвращаемся в первую сцену из Build Settings
        Debug.LogWarning($"[LayoutsListScreen] Сцена '{arSceneName}' не найдена, открываю первую сцену из Build Settings.");

        if (SceneManager.sceneCountInBuildSettings > 0)
            SceneManager.LoadScene(0);
    }
}
