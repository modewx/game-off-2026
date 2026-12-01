using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Credits/Credits Data")]
public class CreditsData : ScriptableObject
{
    [System.Serializable]
    public class Author
    {
        public string authorName;
        public List<string> contributions = new();
    }

    public string title = "Jester";
    public string thanks = "Thank you for playing";
    public List<Author> authors = new();
}
