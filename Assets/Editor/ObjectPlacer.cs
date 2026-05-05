using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

public class ObjectPlacer : EditorWindow
{
    List<GameObject> prefabs = new List<GameObject>();  // Lista de prefabs disponibles
    int selectedPrefabIndex = -1;                       // Prefab seleccionado
    Transform parentInScene;                            // Padre en escena
    GameObject lastInstance;                            // Última instancia creada
    float rotationSpeed = 2f;                           // Velocidad de rotación
    float scaleSpeed = 0.5f;                            // Velocidad de escala
    bool toolEnabled = true;                            // Activar/desactivar herramienta

    /// <summary>
    /// Crea la herramienta en la ventana "Tools"
    /// </summary>
    [MenuItem("Tools/Object Placer")]
    public static void OpenWindow()
    {
        GetWindow<ObjectPlacer>("Object Placer");
    }

    /// <summary>
    /// Activa la GUI en escena cuando se activa la ventana
    /// </summary>
    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    /// <summary>
    /// Desactiva la GUI en escena cuando se desactiva la ventana
    /// </summary>
    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    /// <summary>
    /// Gestiona todo lo que se va a mostrar en la UI de la herramienta
    /// </summary>
    private void OnGUI()
    {
        // Muestra una lista editable de prefabs
        GUILayout.Label("Lista de prefabs", EditorStyles.boldLabel);
        int removeIndex = -1;

        for (int i = 0; i < prefabs.Count; i++)
        {
            // Sección horizontal con un hueco para un prefab (GameObject), botón de seleccionar y botón de eliminar
            EditorGUILayout.BeginHorizontal();

            prefabs[i] = (GameObject)EditorGUILayout.ObjectField(prefabs[i], typeof(GameObject), false);

            if (GUILayout.Button("Seleccionar", GUILayout.Width(90)))
                selectedPrefabIndex = i;

            if (GUILayout.Button("X", GUILayout.Width(25)))
                removeIndex = i;

            EditorGUILayout.EndHorizontal();
        }

        if (removeIndex >= 0)
            prefabs.RemoveAt(removeIndex);

        // Botón de añadir prefab que crea otra sección horizontal
        if (GUILayout.Button("Añadir prefab"))
            prefabs.Add(null);

        EditorGUILayout.Space();

        // Texto para mostrar que prefab se ha seleccionado
        if (selectedPrefabIndex >= 0 && selectedPrefabIndex < prefabs.Count)
        {
            GUILayout.Label("Prefab activo: " + prefabs[selectedPrefabIndex]?.name, EditorStyles.helpBox);
        }
        else
        {
            GUILayout.Label("Ningún prefab seleccionado", EditorStyles.helpBox);
        }

        EditorGUILayout.Space();

        // Selector para meter un transform, por si queremos que los prefabs se instancien como hijos del objeto que introduzcamos
        parentInScene = (Transform)EditorGUILayout.ObjectField(
            "Padre en escena",
            parentInScene,
            typeof(Transform),
            true
        );

        // Sliders de velocidad de rotación y escala
        rotationSpeed = EditorGUILayout.Slider("Velocidad de rotación", rotationSpeed, 0.1f, 10f);
        scaleSpeed = EditorGUILayout.Slider("Velocidad de escala", scaleSpeed, 0.01f, 2f);

        // Toggle de herramienta activa
        toolEnabled = EditorGUILayout.Toggle("Herramienta activa", toolEnabled);

        // Caja de texto con la explicación de cómo funciona la herramienta
        EditorGUILayout.HelpBox(
            "• Click izquierdo en escena: Instanciar prefab\n" +
            "• Arrastrar el ratón: Rotar prefab\n" +
            "• Rueda del ratón: Escalar prefab\n" +
            "• Ctrl+Z: Deshacer instanciación",
            MessageType.Info
        );
    }

    /// <summary>
    /// Gestiona lo que ocurre en la escena con la herramienta activa
    /// </summary>
    private void OnSceneGUI(SceneView sceneView)
    {
        // Si el toggle de herramienta activa está desactivado, abortamos
        if (!toolEnabled)
            return;

        // Capturamos el evento actual
        Event e = Event.current;

        // Haciendo click intentamos instanciar un prefab
        if (e.type == EventType.MouseDown && e.button == 0)
        {
            TryPlaceObject(e);
        }

        // Arrastrando el click intentamos rotar el último prefab o el actual
        if (e.type == EventType.MouseDrag && lastInstance != null && e.button == 0)
        {
            RotateLastInstance(e);
        }

        // Moviendo la rueda del ratón intentamos escalar el último prefab o el actual
        if (e.type == EventType.ScrollWheel && lastInstance != null)
        {
            ScaleLastInstance(e);
        }
    }

    /// <summary>
    /// Gestiona el intento de instanciar un prefab
    /// </summary>
    private void TryPlaceObject(Event e)
    {
        // Si no hay prefab seleccionado, abortamos
        if (selectedPrefabIndex < 0 || selectedPrefabIndex >= prefabs.Count)
            return;

        // Si el objeto del prefab seleccionado no existe, abortamos
        GameObject prefab = prefabs[selectedPrefabIndex];
        if (prefab == null)
            return;

        // Hacemos un raycast, y si choca con algo gestionamos la instanciación
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            // Instanciamos el prefab y lo añadimos al Undo
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Place prefab");

            // Guardamos la posición base, e intentamos que se instancie encima del suelo
            Vector3 pos = hit.point;
            Collider col = instance.GetComponentInChildren<Collider>();
            if (col != null)
            {
                float height = col.bounds.extents.y;
                pos.y += height;
            }
            instance.transform.position = pos;

            // Si existe el padre en escena, lo hacemos hijo del mismo
            if (parentInScene != null)
                instance.transform.SetParent(parentInScene);

            // Marcamos la ultima instancia y usamos el evento
            lastInstance = instance;
            e.Use();
        }
    }

    /// <summary>
    /// Gestiona el intento de rotar un prefab
    /// </summary>
    private void RotateLastInstance(Event e)
    {
        // Lo añadimos al Undo
        Undo.RecordObject(lastInstance.transform, "Rotate prefab");

        // Cogemos el movimiento del ratón en X y lo usamos para calcular la rotación
        float deltaX = e.delta.x;
        lastInstance.transform.Rotate(Vector3.up, deltaX * rotationSpeed, Space.World);
        e.Use();
    }

    /// <summary>
    /// Gestiona el intento de escalar un prefab
    /// </summary>
    /// <param name="e"></param>
    private void ScaleLastInstance(Event e)
    {
        // Lo añadimos al Undo
        Undo.RecordObject(lastInstance.transform, "Scale prefab");

        // Cogemos el movimiento de la rueda del ratón y lo usamos para calcular la escala
        float scaleDelta = -e.delta.y * scaleSpeed;
        Vector3 newScale = lastInstance.transform.localScale + Vector3.one * scaleDelta;

        // Evitamos escala negativa o demasiado pequeña
        float minScale = 0.1f;
        if (newScale.x < minScale) newScale = Vector3.one * minScale;
        lastInstance.transform.localScale = newScale;
        e.Use();
    }
}