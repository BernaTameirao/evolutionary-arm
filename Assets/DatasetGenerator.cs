using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public class DatasetGenerator : MonoBehaviour
{
    [Header("Camera")]
    public Camera captureCamera;

    [Header("Dataset")]
    public int imageWidth = 640;
    public int imageHeight = 360;

    public int numberOfImages = 1000;

    public string datasetFolder = "dataset";

    [Header("Obstacles")]
    public List<GameObject> obstacles;
    public List<GameObject> obstaclesFound;

    [Header("Randomization")]
    public Vector3 minPosition = new Vector3(-2f, 0f, -2f);
    public Vector3 maxPosition = new Vector3(2f, 2f, 2f);

    public Vector3 minScale = new Vector3(0.5f, 0.5f, 0.5f);
    public Vector3 maxScale = new Vector3(2f, 2f, 2f);

    public bool randomizeRotation = true;

    private string imagesPath;
    private string labelsPath;

    private Evolution evScript;

    public void GenerateDataset()
    {   
        evScript = GetComponent<Evolution>();
        obstacles = evScript.obstaclesList;
        obstaclesFound = evScript.obstaclesListFound;

        captureCamera = GetComponent<CreateScene>().spawnedObjects[2, 1].GetComponent<Camera>();
        CreateDirectories();

        // for (int i = 0; i < numberOfImages; i++)
        // {
        //     GenerateExample(i);
        // }
    }

    private void CreateDirectories()
    {
        string root = Path.Combine(
            Application.dataPath,
            "..",
            datasetFolder
        );

        root = Path.GetFullPath(root);

        imagesPath = Path.Combine(root, "images");
        labelsPath = Path.Combine(root, "labels");

        Directory.CreateDirectory(imagesPath);
        Directory.CreateDirectory(labelsPath);
    }

    public void GenerateExample(int index)
    {
        // RandomizeScene();
        // Physics.SyncTransforms();

        List<BoundingBox> boxes =
            GenerateBoundingBoxes();

        Texture2D image =
            CaptureCamera();

        string filename =
            index.ToString("D6");

        SaveImage(
            image,
            filename
        );

        SaveLabels(
            boxes,
            filename
        );

        Destroy(image);
    }

    private void RandomizeScene()
    {
        foreach (GameObject obstacle in obstacles)
        {
            Transform t = obstacle.transform;

            t.position = new Vector3(
                UnityEngine.Random.Range(
                    minPosition.x,
                    maxPosition.x
                ),

                UnityEngine.Random.Range(
                    minPosition.y,
                    maxPosition.y
                ),

                UnityEngine.Random.Range(
                    minPosition.z,
                    maxPosition.z
                )
            );

            t.localScale = new Vector3(
                UnityEngine.Random.Range(
                    minScale.x,
                    maxScale.x
                ),

                UnityEngine.Random.Range(
                    minScale.y,
                    maxScale.y
                ),

                UnityEngine.Random.Range(
                    minScale.z,
                    maxScale.z
                )
            );

            if (randomizeRotation)
            {
                t.rotation = Quaternion.Euler(
                    0f,
                    UnityEngine.Random.Range(0f, 360f),
                    0f
                );
            }
        }
    }

    private Texture2D CaptureCamera()
    {
        RenderTexture renderTexture =
            new RenderTexture(
                imageWidth,
                imageHeight,
                24
            );

        RenderTexture previousTarget =
            captureCamera.targetTexture;

        captureCamera.targetTexture = renderTexture;

        RenderTexture previous =
            RenderTexture.active;

        RenderTexture.active = renderTexture;

        captureCamera.Render();

        Texture2D image =
            new Texture2D(
                imageWidth,
                imageHeight,
                TextureFormat.RGB24,
                false
            );

        image.ReadPixels(
            new Rect(0, 0, imageWidth, imageHeight),
            0,
            0
        );

        image.Apply();

        captureCamera.targetTexture = previousTarget;

        RenderTexture.active = previous;

        renderTexture.Release();
        Destroy(renderTexture);

        return image;
    }

    private List<BoundingBox> GenerateBoundingBoxes()
    {
        List<BoundingBox> boxes =
            new List<BoundingBox>();

        foreach (GameObject obstacle in obstacles)
        {
            BoxCollider collider =
                obstacle.GetComponent<BoxCollider>();

            if (collider == null)
                continue;

            Vector3[] corners =
                GetWorldCorners(collider);

            if (!IsVisible(obstacle, corners))
                continue;

            BoundingBox? box =
                CalculateBoundingBox(corners);

            if (box.HasValue)
            {
                if (obstaclesFound.Contains(obstacle))
                {
                    BoundingBox bbox = box.Value;
                    bbox.classId = 1;
                    box = bbox;
                }

                boxes.Add(box.Value);
            }
        }

        return boxes;
    }

    private bool IsVisible(GameObject obj, Vector3[] corners)
    {
        foreach (Vector3 corner in corners)
        {
            Vector3 screenPoint =
                captureCamera.WorldToViewportPoint(corner);

            // Fora da câmera
            if (
                screenPoint.x < 0 || screenPoint.x > 1 ||
                screenPoint.y < 0 || screenPoint.y > 1 ||
                screenPoint.z <= 0
            )
                continue;

            Ray ray = captureCamera.ViewportPointToRay(
                new Vector3(screenPoint.x, screenPoint.y, 0)
            );

            if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                Mathf.Infinity
            ))
            {
                if (hit.collider.gameObject == obj)
                    return true;
            }
        }

        return false;
    }

    private Vector3[] GetWorldCorners(
        BoxCollider collider
    )
    {
        Vector3 center =
            collider.center;

        Vector3 extents =
            collider.size / 2f;

        Vector3[] corners =
        {
            center + new Vector3(
                -extents.x,
                -extents.y,
                -extents.z
            ),

            center + new Vector3(
                -extents.x,
                -extents.y,
                 extents.z
            ),

            center + new Vector3(
                -extents.x,
                 extents.y,
                -extents.z
            ),

            center + new Vector3(
                -extents.x,
                 extents.y,
                 extents.z
            ),

            center + new Vector3(
                 extents.x,
                -extents.y,
                -extents.z
            ),

            center + new Vector3(
                 extents.x,
                -extents.y,
                 extents.z
            ),

            center + new Vector3(
                 extents.x,
                 extents.y,
                -extents.z
            ),

            center + new Vector3(
                 extents.x,
                 extents.y,
                 extents.z
            )
        };

        for (int i = 0; i < corners.Length; i++)
        {
            corners[i] =
                collider.transform.TransformPoint(
                    corners[i]
                );
        }

        return corners;
    }

    private BoundingBox? CalculateBoundingBox(
        Vector3[] worldCorners
    )
    {
        float minX = float.MaxValue;
        float maxX = float.MinValue;

        float minY = float.MaxValue;
        float maxY = float.MinValue;

        bool hasVisiblePoint = false;

        foreach (Vector3 worldPoint in worldCorners)
        {
            Vector3 screenPoint =
                captureCamera.WorldToScreenPoint(
                    worldPoint
                );

            // Atrás da câmera
            if (screenPoint.z < captureCamera.nearClipPlane)
                continue;

            hasVisiblePoint = true;

            minX = Mathf.Min(
                minX,
                screenPoint.x
            );

            maxX = Mathf.Max(
                maxX,
                screenPoint.x
            );

            minY = Mathf.Min(
                minY,
                screenPoint.y
            );

            maxY = Mathf.Max(
                maxY,
                screenPoint.y
            );
        }

        if (!hasVisiblePoint)
            return null;

        // Não está na imagem
        if (
            maxX < 0 ||
            minX > imageWidth ||
            maxY < 0 ||
            minY > imageHeight
        )
        {
            return null;
        }

        // Recorta para os limites da imagem
        minX = Mathf.Clamp(
            minX,
            0,
            imageWidth
        );

        maxX = Mathf.Clamp(
            maxX,
            0,
            imageWidth
        );

        minY = Mathf.Clamp(
            minY,
            0,
            imageHeight
        );

        maxY = Mathf.Clamp(
            maxY,
            0,
            imageHeight
        );

        float width =
            maxX - minX;

        float height =
            maxY - minY;

        if (width <= 0 || height <= 0)
            return null;

        // Unity:
        //
        // (0,0)
        //      └───────────┐
        //                  │
        //
        // YOLO:
        //
        // (0,0)
        // ┌───────────────┐
        // │               │
        //
        // Portanto invertemos Y.

        float yMinTop =
            imageHeight - maxY;

        float yMaxTop =
            imageHeight - minY;

        float centerX =
            (minX + maxX) / 2f;

        float centerY =
            (yMinTop + yMaxTop) / 2f;

        // Normalização YOLO
        float normalizedCenterX =
            centerX / imageWidth;

        float normalizedCenterY =
            centerY / imageHeight;

        float normalizedWidth =
            width / imageWidth;

        float normalizedHeight =
            height / imageHeight;

        return new BoundingBox
        {
            classId = 0,

            centerX = normalizedCenterX,
            centerY = normalizedCenterY,

            width = normalizedWidth,
            height = normalizedHeight
        };
    }

    private void SaveImage(
        Texture2D image,
        string filename
    )
    {
        byte[] bytes =
            image.EncodeToPNG();

        string path =
            Path.Combine(
                imagesPath,
                filename + ".png"
            );

        File.WriteAllBytes(
            path,
            bytes
        );
    }

    private void SaveLabels(
        List<BoundingBox> boxes,
        string filename
    )
    {
        StringBuilder builder =
            new StringBuilder();

        foreach (BoundingBox box in boxes)
        {
            builder.AppendLine(
                $"{box.classId} " +
                $"{box.centerX:F6} " +
                $"{box.centerY:F6} " +
                $"{box.width:F6} " +
                $"{box.height:F6}"
            );
        }

        string path =
            Path.Combine(
                labelsPath,
                filename + ".txt"
            );

        File.WriteAllText(
            path,
            builder.ToString()
        );
    }
}

[Serializable]
public struct BoundingBox
{
    public int classId;

    public float centerX;
    public float centerY;

    public float width;
    public float height;
}