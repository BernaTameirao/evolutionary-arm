using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class SecondaryCameraDisplay : MonoBehaviour
{
    [Header("Resolution")]
    public int width = 640;
    public int height = 360;

    [Header("Render Interval")]
    public float interval = 0.1f;

    private RenderTexture renderTexture;
    private Camera secondaryCamera;
    private RawImage cameraDisplay;
    private GameObject canvasObject; // [1] Guarda a referência do Canvas criado

    private YOLODetector yolo;
    private Evolution evolution;
    private Gridi gridScript;
    private PathFinding astarScript;
    private ObjectSelector selectorScript;

    private float timer = 0f;

    private void Start(){
        
        GameObject global = GameObject.Find("Global");
        yolo = global.GetComponent<YOLODetector>();
        evolution = global.GetComponent<Evolution>();
        astarScript = global.GetComponent<PathFinding>();
        gridScript = global.GetComponent<Gridi>();
        selectorScript = global.GetComponent<ObjectSelector>();
    }

    public void SetupCamera()
    {
        secondaryCamera = GetComponent<Camera>();

        // RenderTexture
        renderTexture = new RenderTexture(width, height, 24);
        renderTexture.Create();
        secondaryCamera.targetTexture = renderTexture;

        // Cria o Canvas
        canvasObject = new GameObject("Camera Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();

        // Cria o RawImage
        GameObject rawImageObject = new GameObject("Camera Display");
        rawImageObject.transform.SetParent(canvasObject.transform, false);

        cameraDisplay = rawImageObject.AddComponent<RawImage>();
        cameraDisplay.texture = renderTexture;

        // Tamanho do RawImage
        RectTransform rectTransform = rawImageObject.GetComponent<RectTransform>();

        rectTransform.sizeDelta = new Vector2(320, 180);

        // Coloca no canto inferior direito
        rectTransform.anchorMin = new Vector2(1, 0);
        rectTransform.anchorMax = new Vector2(1, 0);

        rectTransform.pivot = new Vector2(1, 0);

        rectTransform.anchoredPosition = new Vector2(-10, 10);

        secondaryCamera.enabled = false;
    }

    private void Update(){
        if(secondaryCamera == null){
            return;
        }

        timer += Time.deltaTime;
        if (timer >= interval)
        {
            timer = 0f;
            secondaryCamera.Render();

            if(evolution.isShowingFog){
                List<Detection> output = yolo.runYOLO(renderTexture);
                DetectObject(output);
            }
        }
    }

    private void OnDestroy()
    {
        if (secondaryCamera != null)
            secondaryCamera.targetTexture = null;

        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }

        if (canvasObject != null)
        {
            Destroy(canvasObject);
        }
    }

    private void DetectObject(List<Detection> detections)
    {
        foreach(Detection detection in detections){

            if(detection.classId == 1) continue;

            float viewportX = detection.x / 640f;
            float viewportY = 1f - detection.y / 360f;

            Ray ray = secondaryCamera.ViewportPointToRay(
                new Vector3(viewportX, viewportY, 0f)
            );

            if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                Mathf.Infinity
            ))
            {
                if(evolution.obstaclesList.Contains(hit.collider.gameObject))
                    DiscoverObject(hit.collider.gameObject);
            }
        }
    }

    private void DiscoverObject(GameObject obj)
    {
        // If the obstacle has not been found
        if(!evolution.obstaclesListFound.Contains(obj)){
            
            // List<Vector3> auxList = new List<Vector3>();
            // foreach (Node n in evolution.pathQueue){
            //     auxList.Add(new Vector3(n.gridX, n.gridY, n.gridZ));
            // }

            // Updates the found obstacles list, and the secondary grid.
            evolution.obstaclesListFound.Add(obj);
            gridScript.AddObstacleToVisibleGrid(obj);
            // robotGridScript.AddObstacleToGrid(col.gameObject);

            // Changes the obstacle color to red, to show it has been found.
            selectorScript.SetObjectColor(obj.GetComponent<Renderer>(), Color.red);

            // If the new obstacle is blocking the a* path, recreates the path.
            Node[,,] auxGrid = gridScript.grid;
            foreach (Node n in evolution.pathQueue){

                if(n.visible_layer >= gridScript.layers){
                    
                    Node currentNode = gridScript.NodeFromWorldPoint(evolution.goal.transform.position);
                    int index = gridScript.path.FindIndex(n => n.worldPosition == currentNode.worldPosition);

                    Node newNode = currentNode;
                    while(newNode.visible_layer >= gridScript.layers){

                        index -= 1;

                        Node auxNode = gridScript.path[index];
                        newNode = auxGrid[auxNode.gridX, auxNode.gridY, auxNode.gridZ];
                    }
  
                    astarScript.ChangePath(newNode.worldPosition);
                    break;
                }
            }
        }
    }
}