using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DrownedTalcum.EditorTools
{
    /// <summary>
    /// Первое открытие проекта: комнаты ещё нет, собираем её сами. Комната от старой версии кода: предлагаем пересобрать.
    /// Если открыта сохранённая сцена автора или в сцене есть правки, не вмешиваемся.
    /// </summary>
    [InitializeOnLoad]
    public static class FirstOpen
    {
        private const string TriedKey = "DrownedTalcum.FirstOpen.Tried." + TestRoomBuilder.Version;

        static FirstOpen()
        {
            if (Application.isBatchMode || SessionState.GetBool(TriedKey, false)) return;
            EditorApplication.update += TryBuild;
        }

        private static void TryBuild()
        {
            // Пока Unity импортирует пакеты и шейдеры, собирать рано.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= TryBuild;
            SessionState.SetBool(TriedKey, true);

            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (TestRoomBuilder.IsOutdated)
            {
                TestRoomBuilder.Build();
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            bool untouched = string.IsNullOrEmpty(scene.path) && !scene.isDirty;
            if (File.Exists(TestRoomBuilder.ScenePath) || !untouched) return;
            TestRoomBuilder.Build();
        }
    }
}
