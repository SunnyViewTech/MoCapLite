using UnityEngine;
using System.Collections.Generic;

public class AvatarController : MonoBehaviour
{
  public Vector3[] WorldPoseLandmarks { get; } = new Vector3[33];
  public Vector3[] FaceLandmarks { get; } = new Vector3[478];
  public Vector3[] LeftHandLandmarks { get; } = new Vector3[21];
  public Vector3[] RightHandLandmarks { get; } = new Vector3[21];

  private Animator _animator;
  private Transform _hips;
  private Transform _chest;
  private Transform _head;
  private Transform _rightUpperArm;
  private Transform _rightLowerArm;
  private Transform _leftUpperArm;
  private Transform _leftLowerArm;
  private Transform _rightUpperLeg;
  private Transform _rightLowerLeg;
  private Transform _rightFoot;
  private Transform _rightToes;
  private Transform _leftUpperLeg;
  private Transform _leftLowerLeg;
  private Transform _leftFoot;
  private Transform _leftToes;
  private Transform _rightHand;
  private Transform[] _rightFingers = new Transform[15];
  private Transform _leftHand;
  private Transform[] _leftFingers = new Transform[15];

  // Per-bone compensation, Inverse(initAxisRot) * bone.rotation at T-pose
  private readonly Dictionary<Transform, Quaternion> _compensation = new();

  // Avatar body orientation at Start, derived from hip/shoulder geometry (not from transform.rotation, to avoid FBX-correction interference)
  private Quaternion _rootInit = Quaternion.identity;

  private void Start()
  {
    _animator = GetComponent<Animator>();
    if (_animator == null) return;

    _rightUpperArm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
    _rightLowerArm = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
    _leftUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
    _leftLowerArm = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
    _rightUpperLeg = _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
    _rightLowerLeg = _animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
    _rightFoot = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
    _rightToes = _animator.GetBoneTransform(HumanBodyBones.RightToes);
    _leftUpperLeg = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
    _leftLowerLeg = _animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
    _leftFoot = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
    _leftToes = _animator.GetBoneTransform(HumanBodyBones.LeftToes);
    _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
    HumanBodyBones[] rFingerBones = {
      HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal,
      HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal,
      HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
      HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal,
      HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal,
    };
    for (int i = 0; i < 15; i++) _rightFingers[i] = _animator.GetBoneTransform(rFingerBones[i]);
    _leftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
    HumanBodyBones[] lFingerBones = {
      HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal,
      HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal,
      HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
      HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal,
      HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal,
    };
    for (int i = 0; i < 15; i++) _leftFingers[i] = _animator.GetBoneTransform(lFingerBones[i]);
    _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
    _chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
    _head = _animator.GetBoneTransform(HumanBodyBones.Head);

    // Derive body orientation from hip/shoulder geometry so FBX-correction rotations don't leak in
    {
      Vector3 hipCenterT = (_leftUpperLeg.position + _rightUpperLeg.position) * 0.5f;
      Vector3 shoulderCenterT = (_leftUpperArm.position + _rightUpperArm.position) * 0.5f;
      Vector3 torsoYT = (shoulderCenterT - hipCenterT).normalized;
      Vector3 hipXT = (_rightUpperLeg.position - _leftUpperLeg.position).normalized;
      Vector3 hipZT = Vector3.Cross(hipXT, torsoYT).normalized;
      _rootInit = Quaternion.LookRotation(hipZT, torsoYT);
    }

    CaptureAllCompensations();
  }

  private void CaptureAllCompensations()
  {
    // Hips, Chest share hipCenter and shoulderCenter
    if (_leftUpperLeg != null && _rightUpperLeg != null
        && _leftUpperArm != null && _rightUpperArm != null)
    {
      Vector3 hipCenterT = (_leftUpperLeg.position + _rightUpperLeg.position) * 0.5f;
      Vector3 shoulderCenterT = (_leftUpperArm.position + _rightUpperArm.position) * 0.5f;
      Vector3 torsoYT = (shoulderCenterT - hipCenterT).normalized;

      if (_hips != null)
      {
        Vector3 hipXT = (_rightUpperLeg.position - _leftUpperLeg.position).normalized;
        Vector3 hipZT = Vector3.Cross(hipXT, torsoYT).normalized;
        StoreCompensation(_hips, Quaternion.LookRotation(hipZT, torsoYT));
      }

      if (_chest != null)
      {
        Vector3 chestXT = (_rightUpperArm.position - _leftUpperArm.position).normalized;
        Vector3 chestZT = Vector3.Cross(chestXT, torsoYT).normalized;
        StoreCompensation(_chest, Quaternion.LookRotation(chestZT, torsoYT));
      }
    }

    // Head, mirror runtime LookRotation(headZ, headY) using Neck-Head for Y and shoulders for X
    Transform neck = _animator.GetBoneTransform(HumanBodyBones.Neck);
    Vector3 headYT = (_head.position - neck.position).normalized;
    Vector3 headXT = (_rightUpperArm.position - _leftUpperArm.position).normalized;
    Vector3 headZT = Vector3.Cross(headXT, headYT).normalized;
    StoreCompensation(_head, Quaternion.LookRotation(headZT, headYT));

    // Arms, X-based
    if (_rightUpperArm != null && _rightLowerArm != null)
      StoreXAxisCompensation(_rightUpperArm, _rightLowerArm.position - _rightUpperArm.position);
    if (_rightLowerArm != null && _rightHand != null)
      StoreXAxisCompensation(_rightLowerArm, _rightHand.position - _rightLowerArm.position);
    if (_leftUpperArm != null && _leftLowerArm != null)
      StoreXAxisCompensation(_leftUpperArm, _leftUpperArm.position - _leftLowerArm.position);
    if (_leftLowerArm != null && _leftHand != null)
      StoreXAxisCompensation(_leftLowerArm, _leftLowerArm.position - _leftHand.position);

    // Legs Y-based, feet Z-based, share legX
    if (_leftUpperLeg != null && _rightUpperLeg != null)
    {
      Vector3 legXT = (_rightUpperLeg.position - _leftUpperLeg.position).normalized;

      if (_rightLowerLeg != null)
        StoreYAxisCompensation(_rightUpperLeg, (_rightUpperLeg.position - _rightLowerLeg.position).normalized, legXT);
      if (_rightLowerLeg != null && _rightFoot != null)
        StoreYAxisCompensation(_rightLowerLeg, (_rightLowerLeg.position - _rightFoot.position).normalized, legXT);
      if (_leftLowerLeg != null)
        StoreYAxisCompensation(_leftUpperLeg, (_leftUpperLeg.position - _leftLowerLeg.position).normalized, legXT);
      if (_leftLowerLeg != null && _leftFoot != null)
        StoreYAxisCompensation(_leftLowerLeg, (_leftLowerLeg.position - _leftFoot.position).normalized, legXT);

      if (_rightFoot != null && _rightToes != null)
        StoreZAxisCompensation(_rightFoot, (_rightToes.position - _rightFoot.position).normalized, legXT);
      if (_leftFoot != null && _leftToes != null)
        StoreZAxisCompensation(_leftFoot, (_leftToes.position - _leftFoot.position).normalized, legXT);
    }

    CaptureHandCompensation(true);
    CaptureHandCompensation(false);
  }

  private void CaptureHandCompensation(bool rightHand)
  {
    Transform hand = rightHand ? _rightHand : _leftHand;
    Transform[] fingers = rightHand ? _rightFingers : _leftFingers;
    if (hand == null) return;

    Transform indexBase = fingers[3];
    Transform middleBase = fingers[6];
    Transform pinkyBase = fingers[12];
    if (indexBase == null || middleBase == null || pinkyBase == null) return;

    Vector3 wristT = hand.position;
    Vector3 toIndexT = (indexBase.position - wristT).normalized;
    Vector3 toPinkyT = (pinkyBase.position - wristT).normalized;
    Vector3 handYT = rightHand
      ? Vector3.Cross(toIndexT, toPinkyT).normalized
      : Vector3.Cross(toPinkyT, toIndexT).normalized;
    Vector3 handXT = rightHand
      ? (middleBase.position - wristT).normalized
      : -(middleBase.position - wristT).normalized;
    Vector3 handZT = Vector3.Cross(handXT, handYT).normalized;

    StoreCompensation(hand, Quaternion.LookRotation(handZT, handYT));

    // Fingers, 5 fingers x 3 segments
    for (int fi = 0; fi < 5; fi++)
    {
      int baseIdx = fi * 3;
      Transform prox = fingers[baseIdx + 0];
      Transform inter = fingers[baseIdx + 1];
      Transform dist = fingers[baseIdx + 2];
      if (prox == null || inter == null || dist == null) continue;

      Vector3[] jointT = new Vector3[4];
      jointT[0] = prox.position;
      jointT[1] = inter.position;
      jointT[2] = dist.position;
      jointT[3] = dist.childCount > 0
        ? dist.GetChild(0).position
        : jointT[2] + (jointT[2] - jointT[1]);

      for (int j = 0; j < 3; j++)
      {
        Vector3 dirT = jointT[j + 1] - jointT[j];
        if (!rightHand) dirT = -dirT;
        if (dirT == Vector3.zero) continue;

        Vector3 fXT = dirT.normalized;
        Vector3 fYT = Vector3.Cross(handZT, fXT).normalized;
        Vector3 fZT = Vector3.Cross(fXT, fYT).normalized;
        if (fZT == Vector3.zero) continue;

        StoreCompensation(fingers[baseIdx + j], Quaternion.LookRotation(fZT, fYT));
      }
    }
  }

  private void StoreCompensation(Transform bone, Quaternion initAxisRot)
  {
    if (bone == null) return;
    _compensation[bone] = Quaternion.Inverse(initAxisRot) * bone.rotation;
  }

  private void StoreXAxisCompensation(Transform bone, Vector3 dir)
  {
    if (bone == null || dir == Vector3.zero) return;
    Vector3 xDir = dir.normalized;
    Vector3 aux = Mathf.Abs(Vector3.Dot(xDir, Vector3.up)) < 0.99f
      ? Vector3.up : (xDir.y > 0 ? -Vector3.right : Vector3.right);
    Vector3 zDir = Vector3.Cross(xDir, aux).normalized;
    Vector3 yDir = Vector3.Cross(zDir, xDir).normalized;
    StoreCompensation(bone, Quaternion.LookRotation(zDir, yDir));
  }

  private void StoreYAxisCompensation(Transform bone, Vector3 yDir, Vector3 xRef)
  {
    if (bone == null || yDir == Vector3.zero) return;
    Vector3 zDir = Vector3.Cross(xRef, yDir).normalized;
    if (zDir == Vector3.zero) return;
    StoreCompensation(bone, Quaternion.LookRotation(zDir, yDir));
  }

  private void StoreZAxisCompensation(Transform bone, Vector3 zDir, Vector3 xRef)
  {
    if (bone == null || zDir == Vector3.zero) return;
    Vector3 yDir = Vector3.Cross(zDir, xRef).normalized;
    if (yDir == Vector3.zero) return;
    StoreCompensation(bone, Quaternion.LookRotation(zDir, yDir));
  }

  private Quaternion GetCompensation(Transform bone)
  {
    return _compensation.TryGetValue(bone, out var rot) ? rot : Quaternion.identity;
  }

  private void LateUpdate()
  {
    var lm = WorldPoseLandmarks;

    // Hips, plane from landmarks 23, 24, 11, 12
    Vector3 hipXDir = (lm[24] - lm[23]).normalized;
    Vector3 hipCenter = (lm[23] + lm[24]) * 0.5f;
    Vector3 shoulderCenter = (lm[11] + lm[12]) * 0.5f;
    Vector3 hipYDir = (shoulderCenter - hipCenter).normalized;
    Vector3 hipZDir = Vector3.Cross(hipXDir, hipYDir).normalized;
    if (_hips != null && hipZDir != Vector3.zero)
      _hips.rotation = _rootInit * Quaternion.LookRotation(hipZDir, hipYDir) * GetCompensation(_hips);

    // Chest
    Vector3 chestXDir = (lm[12] - lm[11]).normalized;
    Vector3 chestYDir = (shoulderCenter - hipCenter).normalized;
    Vector3 chestZDir = Vector3.Cross(chestXDir, chestYDir).normalized;
    if (_chest != null && chestZDir != Vector3.zero)
      _chest.rotation = _rootInit * Quaternion.LookRotation(chestZDir, chestYDir) * GetCompensation(_chest);

    // Arms
    SetBoneRotationX(_rightUpperArm, lm[14] - lm[12]);
    SetBoneRotationX(_rightLowerArm, lm[16] - lm[14]);
    SetBoneRotationX(_leftUpperArm, lm[11] - lm[13]);
    SetBoneRotationX(_leftLowerArm, lm[13] - lm[15]);

    // Legs, share legXDir
    Vector3 legXDir = (lm[24] - lm[23]).normalized;
    SetBoneRotationY(_rightUpperLeg, (lm[24] - lm[26]).normalized, legXDir);
    SetBoneRotationY(_rightLowerLeg, (lm[26] - lm[28]).normalized, legXDir);
    SetBoneRotationY(_leftUpperLeg, (lm[23] - lm[25]).normalized, legXDir);
    SetBoneRotationY(_leftLowerLeg, (lm[25] - lm[27]).normalized, legXDir);

    // Feet
    if (_rightFoot != null)
    {
      Vector3 rFootZDir = (lm[32] - lm[28]).normalized;
      Vector3 rFootYDir = Vector3.Cross(rFootZDir, legXDir).normalized;
      if (rFootYDir != Vector3.zero)
        _rightFoot.rotation = _rootInit * Quaternion.LookRotation(rFootZDir, rFootYDir) * GetCompensation(_rightFoot);
    }
    if (_leftFoot != null)
    {
      Vector3 lFootZDir = (lm[31] - lm[27]).normalized;
      Vector3 lFootYDir = Vector3.Cross(lFootZDir, legXDir).normalized;
      if (lFootYDir != Vector3.zero)
        _leftFoot.rotation = _rootInit * Quaternion.LookRotation(lFootZDir, lFootYDir) * GetCompensation(_leftFoot);
    }

    // Head, face landmarks 10, 152, 33, 263
    var fl = FaceLandmarks;
    Vector3 headYDir = (fl[10] - fl[152]).normalized;
    Vector3 headXDir = (fl[33] - fl[263]).normalized;
    Vector3 headZDir = Vector3.Cross(headXDir, headYDir).normalized;
    if (_head != null && headZDir != Vector3.zero)
      _head.rotation = _rootInit * Quaternion.LookRotation(headZDir, headYDir) * GetCompensation(_head);

    UpdateHand(true);
    UpdateHand(false);
  }

  private void UpdateHand(bool rightHand)
  {
    var h = rightHand ? RightHandLandmarks : LeftHandLandmarks;
    if (h[0] == Vector3.zero) return;

    Vector3 toIndex = (h[5] - h[0]).normalized;
    Vector3 toPinky = (h[17] - h[0]).normalized;
    Vector3 handYDir = rightHand
      ? Vector3.Cross(toIndex, toPinky).normalized
      : Vector3.Cross(toPinky, toIndex).normalized;
    Vector3 handXDir = rightHand
      ? (h[9] - h[0]).normalized
      : -(h[9] - h[0]).normalized;
    if (handXDir == Vector3.zero) return;
    Vector3 handZDir = Vector3.Cross(handXDir, handYDir).normalized;

    Transform hand = rightHand ? _rightHand : _leftHand;
    if (hand != null)
      hand.rotation = _rootInit * Quaternion.LookRotation(handZDir, handYDir) * GetCompensation(hand);

    Transform[] fingers = rightHand ? _rightFingers : _leftFingers;
    int[] fingerStarts = { 1, 5, 9, 13, 17 };
    for (int fi = 0; fi < 5; fi++)
    {
      int start = fingerStarts[fi];
      for (int j = 0; j < 3; j++)
      {
        int idx = start + j;
        Vector3 dir = rightHand ? (h[idx + 1] - h[idx]) : -(h[idx + 1] - h[idx]);
        if (dir == Vector3.zero) continue;
        var bone = fingers[fi * 3 + j];
        if (bone == null) continue;
        Vector3 fXDir = dir.normalized;
        Vector3 fYDir = Vector3.Cross(handZDir, fXDir).normalized;
        Vector3 fZDir = Vector3.Cross(fXDir, fYDir).normalized;
        bone.rotation = _rootInit * Quaternion.LookRotation(fZDir, fYDir) * GetCompensation(bone);
      }
    }
  }

  private void SetBoneRotationY(Transform bone, Vector3 yDir, Vector3 xRef)
  {
    if (bone == null || yDir == Vector3.zero) return;
    Vector3 zDir = Vector3.Cross(xRef, yDir).normalized;
    if (zDir == Vector3.zero) return;
    bone.rotation = _rootInit * Quaternion.LookRotation(zDir, yDir) * GetCompensation(bone);
  }

  private void SetBoneRotationX(Transform bone, Vector3 dir)
  {
    if (bone == null || dir == Vector3.zero) return;
    Vector3 xDir = dir.normalized;
    Vector3 aux = Mathf.Abs(Vector3.Dot(xDir, Vector3.up)) < 0.99f
      ? Vector3.up : (xDir.y > 0 ? -Vector3.right : Vector3.right);
    Vector3 zDir = Vector3.Cross(xDir, aux).normalized;
    Vector3 yDir = Vector3.Cross(zDir, xDir).normalized;
    bone.rotation = _rootInit * Quaternion.LookRotation(zDir, yDir) * GetCompensation(bone);
  }
}
