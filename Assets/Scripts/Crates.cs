using System.Collections.Generic;
using UnityEngine;

public class Crates : MonoBehaviour
{
    private readonly string[][] levels = {
        new[] {"#######","#     #","# @$. #","#     #","#######"},
        new[] {"########","#      #","# .  . #","# $$   #","# @    #","########"},
        new[] {"#########","#   #   #","# $ .   #","#   #   #","# @ $ . #","#       #","#########"},
        new[] {"#########","# .   . #","#  ##   #","# $  $  #","#   @   #","#       #","#########"},
        new[] {"#########","# . . . #","#       #","# $ $ $ #","#   @   #","#       #","#########"},
        new[] {"##########","# .   .  #","#   #    #","# $$#    #","#   @    #","#        #","##########"}
    };
    private readonly HashSet<Vector2Int> walls = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> goals = new HashSet<Vector2Int>();
    private readonly Dictionary<Vector2Int, SpriteRenderer> crates = new Dictionary<Vector2Int, SpriteRenderer>();
    private readonly Stack<Snapshot> undo = new Stack<Snapshot>();
    private readonly List<Texture2D> textures = new List<Texture2D>();
    private readonly List<Sprite> sprites = new List<Sprite>();
    private class Snapshot
    {
        public Vector2Int Player;
        public Vector2Int[] Crates;
        public int Moves;
    }
    private Camera boardCamera;
    private Transform board;
    private SpriteRenderer technician;
    private Sprite floorArt, wallArt, goalArt, crateArt, chargedArt, playerArt;
    private Vector2Int position;
    private int level, moves, width, height, unlocked;
    private bool solved;
    private readonly Color paper = new Color(.94f,.91f,.81f);
    private readonly Color ink = new Color(.16f,.25f,.23f);
    private readonly Color green = new Color(.18f,.55f,.42f);
    private readonly Color rust = new Color(.84f,.48f,.21f);
    private const int TilePixels = 32;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() => new GameObject("Circuit Crates").AddComponent<Crates>();

    private void Start()
    {
        boardCamera=new GameObject("Board camera").AddComponent<Camera>();
        boardCamera.transform.SetParent(transform);
        boardCamera.transform.position=new Vector3(0,0,-10);
        boardCamera.orthographic=true;
        boardCamera.clearFlags=CameraClearFlags.SolidColor;
        boardCamera.backgroundColor=paper;
        GenerateArt();
        unlocked=Mathf.Clamp(PlayerPrefs.GetInt("CircuitCrates.Unlocked",0),0,levels.Length-1);
        Load(0);
    }

    private Sprite Draw(System.Func<int,int,Color> pixel)
    {
        var texture=new Texture2D(TilePixels,TilePixels,TextureFormat.RGBA32,false);
        texture.filterMode=FilterMode.Point;
        var pixels=new Color[TilePixels*TilePixels];
        for(int y=0;y<TilePixels;y++)
            for(int x=0;x<TilePixels;x++) pixels[y*TilePixels+x]=pixel(x,y);
        texture.SetPixels(pixels);
        texture.Apply();
        Sprite sprite=Sprite.Create(texture,new Rect(0,0,TilePixels,TilePixels),new Vector2(.5f,.5f),TilePixels);
        textures.Add(texture); sprites.Add(sprite);
        return sprite;
    }

    private void GenerateArt()
    {
        Color grid=new Color(.83f,.80f,.68f);
        floorArt=Draw((x,y)=>x==0||y==0?grid:paper);
        wallArt=Draw((x,y)=>x<2||x>29||y<2||y>29?ink:(y%8==0||((x+(y/8%2)*8)%16==0)?ink:new Color(.38f,.45f,.39f)));
        goalArt=Draw((x,y)=>{
            float distance=Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f));
            return distance>=8&&distance<=11?green:distance<4?green:Color.clear;
        });
        crateArt=CrateSprite(rust);
        chargedArt=CrateSprite(green);
        playerArt=Draw((x,y)=>{
            if(x<7||x>24||y<3||y>28) return Color.clear;
            if(y>22) return new Color(.93f,.74f,.39f);
            if(y>17&&y<21&&x>9&&x<23) return ink;
            if(y<8) return ink;
            return green;
        });
    }

    private Sprite CrateSprite(Color color) => Draw((x,y)=>{
        if(x<3||x>28||y<3||y>28) return Color.clear;
        if(x<5||x>26||y<5||y>26) return ink;
        if(Mathf.Abs(x-y)<2||Mathf.Abs(x+y-31)<2) return paper;
        return color;
    });

    private Vector3 At(Vector2Int cell) => new Vector3(cell.x-(width-1)*.5f,(height-1)*.5f-cell.y,0);

    private SpriteRenderer Place(string name,Sprite sprite,Vector2Int cell,int order)
    {
        var item=new GameObject(name);
        item.transform.SetParent(board,false);
        item.transform.localPosition=At(cell);
        var renderer=item.AddComponent<SpriteRenderer>();
        renderer.sprite=sprite;
        renderer.sortingOrder=order;
        return renderer;
    }

    private void Load(int index)
    {
        level=index; moves=0; solved=false; undo.Clear(); walls.Clear(); goals.Clear(); crates.Clear();
        if(board!=null) Destroy(board.gameObject);
        board=new GameObject("Puzzle grid").transform;
        board.SetParent(transform,false);
        string[] map=levels[level];
        width=map[0].Length; height=map.Length;
        FitCamera();
        for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                var cell=new Vector2Int(x,y);
                char tile=map[y][x];
                Place("Floor",floorArt,cell,0);
                if(tile=='#') { walls.Add(cell);Place("Wall",wallArt,cell,1); }
                else if(tile=='.') { goals.Add(cell);Place("Socket",goalArt,cell,1); }
                else if(tile=='$') crates[cell]=Place("Crate",crateArt,cell,2);
                else if(tile=='@') { position=cell;technician=Place("Technician",playerArt,cell,3); }
            }
    }

    private void FitCamera()
    {
        boardCamera.orthographicSize=Mathf.Max(height*.5f+1.6f,width/(2*boardCamera.aspect)+1.4f);
    }
    private bool Blocked(Vector2Int cell)=>cell.x<0||cell.y<0||cell.x>=width||cell.y>=height||walls.Contains(cell);

    private void Move(Vector2Int direction)
    {
        if(solved) return;
        Vector2Int next=position+direction;
        if(Blocked(next)) return;
        bool push=crates.TryGetValue(next,out SpriteRenderer crate);
        Vector2Int beyond=next+direction;
        if(push&&(Blocked(beyond)||crates.ContainsKey(beyond))) return;
        var captured=new Vector2Int[crates.Count];
        crates.Keys.CopyTo(captured,0);
        undo.Push(new Snapshot{Player=position,Crates=captured,Moves=moves});
        if(push)
        {
            crates.Remove(next);
            crates.Add(beyond,crate);
            crate.transform.localPosition=At(beyond);
            crate.sprite=goals.Contains(beyond)?chargedArt:crateArt;
        }
        position=next; moves++;
        technician.transform.localPosition=At(position);
        solved=goals.SetEquals(crates.Keys);
        if(solved)
        {
            string key=$"CircuitCrates.Level{level}.Best";
            int best=PlayerPrefs.GetInt(key,0);
            if(best==0||moves<best) PlayerPrefs.SetInt(key,moves);
            unlocked=Mathf.Max(unlocked,Mathf.Min(level+1,levels.Length-1));
            PlayerPrefs.SetInt("CircuitCrates.Unlocked",unlocked);
            PlayerPrefs.Save();
        }
    }

    private void Undo()
    {
        if(undo.Count==0) return;
        Snapshot state=undo.Pop();
        foreach(SpriteRenderer crate in crates.Values) Destroy(crate.gameObject);
        crates.Clear();
        foreach(Vector2Int cell in state.Crates)
            crates[cell]=Place("Crate",goals.Contains(cell)?chargedArt:crateArt,cell,2);
        position=state.Player; moves=state.Moves; solved=false;
        technician.transform.localPosition=At(position);
    }

    private void Update()
    {
        FitCamera();
        if(Input.GetKeyDown(KeyCode.R)) { Load(level); return; }
        if(Input.GetKeyDown(KeyCode.Z)) { Undo(); return; }
        if(Input.GetKeyDown(KeyCode.Return)&&solved&&level<levels.Length-1) { Load(level+1);return; }
        for(int i=0;i<=unlocked;i++)
            if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) { Load(i);return; }
        if(Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.UpArrow)) Move(Vector2Int.down);
        else if(Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.DownArrow)) Move(Vector2Int.up);
        else if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow)) Move(Vector2Int.left);
        else if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow)) Move(Vector2Int.right);
    }

    private void OnGUI()
    {
        float scale=Mathf.Min(Screen.width/1000f,Screen.height/650f);
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        float w=Screen.width/scale,h=Screen.height/scale;
        var heading=new GUIStyle(GUI.skin.label){fontSize=30,fontStyle=FontStyle.Bold};
        heading.normal.textColor=ink;
        var text=new GUIStyle(GUI.skin.label){fontSize=16};
        text.normal.textColor=ink;
        GUI.Label(new Rect(26,16,350,42),"Circuit Crates",heading);
        GUI.Label(new Rect(28,58,400,25),$"Workshop {level+1}/{levels.Length}     Moves {moves}",text);
        int best=PlayerPrefs.GetInt($"CircuitCrates.Level{level}.Best",0);
        GUI.Label(new Rect(w-210,27,190,25),best==0?"Best: —":$"Best: {best} moves",text);
        for(int i=0;i<levels.Length;i++)
        {
            GUI.enabled=i<=unlocked;
            if(GUI.Button(new Rect(w*.5f-126+i*42,h-80,38,30),$"{i+1}")) Load(i);
        }
        GUI.enabled=true;
        GUI.Label(new Rect(28,h-42,850,25),"WASD / arrows move   Z undo   R reset   1–6 select unlocked level",text);
        if(solved)
        {
            GUI.Box(new Rect(w*.5f-150,h-150,300,58),"");
            GUI.Label(new Rect(w*.5f-140,h-147,280,22),level==levels.Length-1?"All circuits restored!":"Circuit restored!",text);
            if(level<levels.Length-1&&GUI.Button(new Rect(w*.5f-100,h-123,200,26),"Next workshop [Enter]")) Load(level+1);
        }
    }

    private void OnDestroy()
    {
        foreach(Sprite sprite in sprites) Destroy(sprite);
        foreach(Texture2D texture in textures) Destroy(texture);
    }
}
