using UnityEngine;

[RequireComponent(typeof(AvatarController))]
public class LandmarkGizmos : MonoBehaviour
{
  public Vector3 poseOrigin = new Vector3(1f, 1f, 0f);
  public Vector3 faceOrigin = new Vector3(-0.2f, 2f, 0f);
  public Vector3 handOrigin = new Vector3(-0.2f, 2f, 0f);

  private AvatarController _avatar;

  private static readonly (int, int)[] PoseConnections = {
    (0,1),(1,2),(2,3),(3,7),
    (0,4),(4,5),(5,6),(6,8),
    (9,10),
    (11,13),(13,15),
    (15,17),(15,19),(15,21),(17,19),
    (12,14),(14,16),
    (16,18),(16,20),(16,22),(18,20),
    (11,12),(12,24),(24,23),(23,11),
    (23,25),(25,27),(27,29),(27,31),(29,31),
    (24,26),(26,28),(28,30),(28,32),(30,32),
  };

  private static readonly int[] FaceOval = {
    10,338,297,332,284,251,389,356,454,323,361,288,
    397,365,379,378,400,377,152,148,176,149,150,
    136,172,58,132,93,234,127,162,21,54,103,67,109,10
  };
  private static readonly int[] LeftEye = {
    33,7,163,144,145,153,154,155,133,173,157,158,159,160,161,246,33
  };
  private static readonly int[] RightEye = {
    263,249,390,373,374,380,381,382,362,398,384,385,386,387,388,466,263
  };
  private static readonly int[] LeftEyebrow = { 46,53,52,65,55,107 };
  private static readonly int[] RightEyebrow = { 276,283,282,295,285,336 };
  private static readonly int[] LipsOuter = {
    61,146,91,181,84,17,314,405,321,375,291,409,270,269,267,0,37,39,40,185,61
  };
  private static readonly int[] LipsInner = {
    78,95,88,178,87,14,317,402,318,324,308,415,310,311,312,13,82,81,80,191,78
  };
  private static readonly int[] NoseBridge = { 168,6,197,195,5,4,1,19,94,2 };

  private static readonly int[][] HandFingers = {
    new[]{ 0,1,2,3,4 },
    new[]{ 0,5,6,7,8 },
    new[]{ 5,9,10,11,12 },
    new[]{ 9,13,14,15,16 },
    new[]{ 13,17,18,19,20 },
    new[]{ 0,17 },
  };

  private void Awake()
  {
    _avatar = GetComponent<AvatarController>();
  }

  private void OnDrawGizmos()
  {
    if (_avatar == null) return;

    DrawPose();
    DrawFace();
    DrawHand(_avatar.RightHandLandmarks, handOrigin, Color.white);
    DrawHand(_avatar.LeftHandLandmarks, handOrigin, Color.red);
  }

  private void DrawPose()
  {
    var lm = _avatar.WorldPoseLandmarks;
    if (lm == null || lm.Length < 33) return;
    if (lm[0] == Vector3.zero && lm[11] == Vector3.zero) return;

    for (int i = 0; i < 33; i++)
    {
      Gizmos.color = (i == 11 || i == 23) ? Color.red : Color.green;
      Gizmos.DrawSphere(lm[i] + poseOrigin, 0.01f);
    }

    Gizmos.color = Color.cyan;
    foreach (var (a, b) in PoseConnections)
      Gizmos.DrawLine(lm[a] + poseOrigin, lm[b] + poseOrigin);
  }

  private void DrawFace()
  {
    var f = _avatar.FaceLandmarks;
    if (f == null || f[0] == Vector3.zero) return;

    Gizmos.color = Color.yellow;
    Gizmos.DrawSphere(f[10] + faceOrigin, 0.005f);   // forehead
    Gizmos.DrawSphere(f[33] + faceOrigin, 0.005f);   // right eye outer
    Gizmos.color = Color.red;
    Gizmos.DrawSphere(f[152] + faceOrigin, 0.005f);  // chin
    Gizmos.DrawSphere(f[263] + faceOrigin, 0.005f);  // left eye outer

    Gizmos.color = new Color(1f, 0.8f, 0.5f, 0.5f);
    DrawContour(f, FaceOval, faceOrigin);
    DrawContour(f, LeftEye, faceOrigin);
    DrawContour(f, RightEye, faceOrigin);
    DrawContour(f, LeftEyebrow, faceOrigin);
    DrawContour(f, RightEyebrow, faceOrigin);
    DrawContour(f, LipsOuter, faceOrigin);
    DrawContour(f, LipsInner, faceOrigin);
    DrawContour(f, NoseBridge, faceOrigin);
  }

  private void DrawHand(Vector3[] h, Vector3 offset, Color color)
  {
    if (h == null || h[0] == Vector3.zero) return;

    Color anchor = color == Color.red ? Color.yellow : Color.red;
    for (int i = 0; i < 21; i++)
    {
      Gizmos.color = (i == 0 || i == 5 || i == 17) ? anchor : color;
      Gizmos.DrawSphere(h[i] + offset, 0.003f);
    }

    Gizmos.color = color;
    foreach (var chain in HandFingers)
      for (int i = 0; i < chain.Length - 1; i++)
        Gizmos.DrawLine(h[chain[i]] + offset, h[chain[i + 1]] + offset);
  }

  private static void DrawContour(Vector3[] f, int[] indices, Vector3 offset)
  {
    for (int i = 0; i < indices.Length - 1; i++)
      Gizmos.DrawLine(f[indices[i]] + offset, f[indices[i + 1]] + offset);
  }
}
