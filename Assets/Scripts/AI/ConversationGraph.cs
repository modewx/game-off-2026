
using System.Collections.Generic;

public class StateGraph<T>
{
    private Dictionary<T, List<T>> adjacencyList = new Dictionary<T, List<T>>();

    public void AddNode(T node)
    {
        if (!adjacencyList.ContainsKey(node))
            adjacencyList[node] = new List<T>();
    }

    public void AddEdge(T from, T to, bool bidirectional = true)
    {
        AddNode(from);
        AddNode(to);

        adjacencyList[from].Add(to);
        if (bidirectional)
        {
            adjacencyList[to].Add(from);
        }
    }

    public List<T> GetNeighbors(T node)
    {
        return adjacencyList.ContainsKey(node) ? adjacencyList[node] : new List<T>();
    }
}