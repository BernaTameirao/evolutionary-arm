using UnityEngine;

public class ObjectSelector : MonoBehaviour
{

    private GameObject clickedObject;

    private Color originalColor;
    private GameObject previousObject;

    private MaterialPropertyBlock propBlock;
    private static readonly int ColorPropID = Shader.PropertyToID("_Color");

    void Awake(){
        propBlock = new MaterialPropertyBlock();
    }

    void Update()
    {
        
        // Check for left mouse button click
        if (Input.GetMouseButtonDown(0)) // 0 = Left Mouse Button
        {
            // Create a ray from the camera to the mouse position
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            // Perform the raycast
            if (Physics.Raycast(ray, out hit))
            {
                // Check if the raycast hit something
                clickedObject = hit.collider.gameObject;

                if(previousObject != null){

                    ResetObjectColor();
                }
                HighlightObject(clickedObject);

                previousObject = clickedObject;
            } else {
                
                clickedObject = null;
                if(previousObject != null){

                    ResetObjectColor();
                }
            }
        } else if(clickedObject != null){
            
            Renderer renderer = clickedObject.GetComponent<Renderer>();
            if(GetObjectColor(renderer)*2 != originalColor){

                originalColor = GetObjectColor(renderer);
                SetObjectColor(renderer, originalColor * 0.5f);
            }
        }
    }

    /// <summary>
    /// Highlights the object, changing its color
    /// <parameters>
    /// obj (GameObject): The object that will be highlighted
    private void HighlightObject(GameObject obj)
    {
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null)
        {
            originalColor = GetObjectColor(renderer);
            SetObjectColor(renderer, originalColor * 0.5f);
        }
    }

    /// <summary>
    /// Reset the object color to the original
    private void ResetObjectColor()
    {
        Renderer renderer = previousObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            SetObjectColor(renderer, originalColor);
        }
    }

    /// <summary>
    /// Returns the clicked object.
    public GameObject getClickedObject(){

        return clickedObject;
    }

    private Color GetObjectColor(Renderer renderer)
    {
        renderer.GetPropertyBlock(propBlock);
        if (propBlock.HasColor(ColorPropID))
            return propBlock.GetColor(ColorPropID);

        return renderer.sharedMaterial.color;
    }

    public void SetObjectColor(Renderer renderer, Color color)
    {
        renderer.GetPropertyBlock(propBlock);
        propBlock.SetColor(ColorPropID, color);
        renderer.SetPropertyBlock(propBlock);
    }
}

