using UnityEngine;
using Unity.Sentis;
using System;
using System.Collections.Generic;
using System.Linq;

public class YOLODetector : MonoBehaviour
{
    public ModelAsset modelAsset;

    private Model model;
    private Worker worker;

    void Start()
    {
        model = ModelLoader.Load(modelAsset);

        worker = new Worker(
            model,
            BackendType.GPUCompute
        );
    }

    void OnDestroy()
    {
        worker?.Dispose();
    }

    public List<Detection> runYOLO(RenderTexture texture)
    {   
        RenderTexture letterboxed = Letterbox(texture);

        Tensor<float> input = new Tensor<float>(
            new TensorShape(1, 3, 640, 640)
        );
        TextureConverter.ToTensor(
            letterboxed,
            input,
            new TextureTransform()
        );

        worker.Schedule(input);

        Tensor<float> output = worker.PeekOutput() as Tensor<float>;
        Tensor<float> readableOutput = output.ReadbackAndClone();

        List<Detection> decoded = DecodeOutput(readableOutput, 0.6f);
        List<Detection> bboxs = NMS(decoded, 0.8f);

        input.Dispose();
        readableOutput.Dispose();

        if (RenderTexture.active == letterboxed)
            RenderTexture.active = null;

        letterboxed.Release();
        Destroy(letterboxed);

        return bboxs;
    }

    List<Detection> DecodeOutput(Tensor<float> output, float confidenceThreshold = 0.8f)
    {
        List<Detection> detections = new List<Detection>();

        const int numClasses = 2;
        const int numCandidates = 8400;

        for (int i = 0; i < numCandidates; i++)
        {
            float x = output[0, 0, i];
            float y = output[0, 1, i];
            float width = output[0, 2, i];
            float height = output[0, 3, i];

            // Encontrar a classe com maior score
            int classId = -1;
            float confidence = 0f;

            for (int c = 0; c < numClasses; c++)
            {
                float score = output[0, 4 + c, i];

                if (score > confidence)
                {
                    confidence = score;
                    classId = c;
                }
            }

            if (confidence < confidenceThreshold)
                continue;

            detections.Add(new Detection
            {
                classId = classId,
                confidence = confidence,

                x = x,
                y = y - 140f,

                width = width,
                height = height
            });
        }

        return detections;
    }

    private RenderTexture Letterbox(RenderTexture source)
    {
        int targetSize = 640;

        RenderTexture result = new RenderTexture(
            targetSize,
            targetSize,
            0,
            RenderTextureFormat.ARGB32
        );

        result.Create();

        Color paddingColor = new Color(
            114f / 255f,
            114f / 255f,
            114f / 255f,
            1f
        );

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = result;

        GL.Clear(true, true, paddingColor);

        RenderTexture.active = previous;

        Graphics.Blit(
            source,
            result,
            new Vector2(1f, 360f / 640f),
            new Vector2(0f, 140f / 640f)
        );

        return result;
    }

    private List<Detection> NMS(List<Detection> detections, float iouThreshold = 0.5f){

        float CalculateIoU(Detection a, Detection b)
        {
            float x1 = Mathf.Max(a.x, b.x);
            float y1 = Mathf.Max(a.y, b.y);

            float x2 = Mathf.Min(
                a.x + a.width,
                b.x + b.width
            );

            float y2 = Mathf.Min(
                a.y + a.height,
                b.y + b.height
            );

            float intersectionWidth = Mathf.Max(0, x2 - x1);
            float intersectionHeight = Mathf.Max(0, y2 - y1);

            float intersectionArea =
                intersectionWidth * intersectionHeight;

            float areaA = a.width * a.height;
            float areaB = b.width * b.height;

            float unionArea =
                areaA + areaB - intersectionArea;

            if (unionArea <= 0)
                return 0;

            return intersectionArea / unionArea;
        }

        List<Detection> result = new List<Detection>();

        // Agrupa as detecções por classe
        var detectionsByClass = detections
            .GroupBy(d => d.classId);

        foreach (var classGroup in detectionsByClass)
        {
            // Maior confiança primeiro
            List<Detection> remaining = classGroup
                .OrderByDescending(d => d.confidence)
                .ToList();

            while (remaining.Count > 0)
            {
                // A detecção com maior confiança
                Detection best = remaining[0];

                result.Add(best);

                remaining.RemoveAt(0);

                // Remove caixas que possuem IoU muito alto
                remaining.RemoveAll(
                    detection =>
                        CalculateIoU(best, detection) > iouThreshold
                );
            }
        }

        return result;
    }
}

[Serializable]
public struct Detection
{
    public int classId;
    public float confidence;

    public float x;
    public float y;
    public float width;
    public float height;
}