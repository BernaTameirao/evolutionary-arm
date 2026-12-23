//This code defines the Node class, which is the basic component of the grid

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Node
{
    public bool walkable;
    public readonly Vector3 worldPosition;
    public readonly int gridX;
    public readonly int gridY;
    public readonly int gridZ;

    public float gCost;   //In A*, gCost is the distance between the starting point and the node
    public float hCost;   //In A*, hCost is the distance between the arrival point and the node
    public float rhs;

    public Node parent;
    public List<Node> neighbours;

    public int layer; //later added for the 3d arm project, usedd to indicate if it is part of a layer
    public int visible_layer;

    public Node(bool _walkable, Vector3 _worldPos, int _gridX, int _gridY, int _gridZ, int _layer)
    {
        this.walkable = _walkable;
        this.worldPosition = _worldPos;
        this.gridX = _gridX;
        this.gridY = _gridY;
        this.gridZ = _gridZ;
        //0 means a blank node, with no layer. not to be confuded with the unity layer, this is a node not a gameobject!
        //layers + 1 will represent an obstacle
        this.layer = _walkable ?  0 : _layer +1;

        this.visible_layer = 0;
    }

    public float fCost
    {
        get{
            return gCost + hCost;
        }
    }
}