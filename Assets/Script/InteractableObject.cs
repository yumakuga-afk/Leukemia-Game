using UnityEngine;

public abstract class InteractableObject : MonoBehaviour
{
    protected Material mat;

    protected virtual void Start()
    {
        if (TryGetComponent<Renderer>(out var rend))
            mat = rend.material;
        HideHighlight();
    }
    /// <summary>
    /// The Effect when object in area
    /// Need to change
    /// </summary>
    public void ShowHighlight()
    {
        // if(mat !=null)
        //     mat.color = new Color(mat.color.r,mat.color.g,mat.color.b, 1f);
    }

    public void HideHighlight()
    {
        // if(mat != null)
        // {
        //     // Debug.Log("work");
        //      mat.color = new Color(mat.color.r,mat.color.g,mat.color.b, 0f);
        // }
    }



    public abstract void Interact();
}