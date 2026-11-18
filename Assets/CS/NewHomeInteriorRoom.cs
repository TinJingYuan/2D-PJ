using UnityEngine;

// Editable dimensions; temporary native geometry, no external artwork required.
[ExecuteAlways]
public class NewHomeInteriorRoom : MonoBehaviour
{
    // Furniture is authored in the selected interior scenes; old scenes retain their preview.
    public bool bakedFurniture;
    private GameObject generated;
    private Sprite square;
    private void OnEnable()
    {
        if (generated != null) return;
        generated = new GameObject("RoomPreview");
        generated.hideFlags = HideFlags.DontSave;
        generated.transform.SetParent(transform, false);
        square = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height), Vector2.one * .5f, Texture2D.whiteTexture.width);
        square.hideFlags = HideFlags.DontSave;
        Part("Floor",0,0,12,7,new Color(.3f,.23f,.15f),-5,false);
        for (int i = 0; i < 12; i++) Part("FloorSeam",-5.5f+i,0,.025f,7,new Color(.22f,.16f,.1f),-4,false);
        Part("NorthWall",0,3.5f,12.4f,.4f,new Color(.19f,.13f,.08f),0,true);
        Part("SouthWall",0,-3.5f,12.4f,.4f,new Color(.19f,.13f,.08f),0,true);
        Part("WestWall",-6,0,.4f,7,new Color(.19f,.13f,.08f),0,true);
        Part("EastWall",6,0,.4f,7,new Color(.19f,.13f,.08f),0,true);
        if (!bakedFurniture)
        {
            Part("SleepingMat",3,1.2f,2.4f,1.5f,new Color(.55f,.44f,.27f),-2,false);
            Part("Pillow",3,1.65f,1.5f,.35f,new Color(.7f,.63f,.47f),-1,false);
            Part("DoorThreshold",0,-2.8f,1.4f,.3f,new Color(.5f,.35f,.18f),-1,false);
        }
    }
    private void Part(string name,float x,float y,float w,float h,Color color,int order,bool wall)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.hideFlags = HideFlags.DontSave;
        go.transform.SetParent(generated.transform,false);
        go.transform.localPosition = new Vector3(x,y,0);
        go.transform.localScale = new Vector3(w,h,1);
        var sr = go.GetComponent<SpriteRenderer>(); sr.sprite = square; sr.color = color; sr.sortingOrder = order;
        if (wall) go.AddComponent<BoxCollider2D>().size = Vector2.one;
    }
    private void OnDisable()
    {
        if (Application.isPlaying) { Destroy(generated); Destroy(square); }
        else { DestroyImmediate(generated); DestroyImmediate(square); }
        generated = null; square = null;
    }
}
