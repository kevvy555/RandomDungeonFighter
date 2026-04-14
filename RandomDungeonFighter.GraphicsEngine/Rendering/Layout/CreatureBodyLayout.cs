using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

/// <summary>
/// Computes the spatial layout for every renderable body part on a creature.
/// All offsets are normalised so that torso Width = 1.0.
/// Conversion to screen pixels happens at draw time.
///
/// Layout: front-facing standing view (like looking at a person face-on).
///   Torso at Y=0 (centre of figure).
///   Head above torso (negative Y = up on screen).
///   Arms hang DOWN from torso top-side edges (positive Y = down on screen).
///   Legs hang DOWN from torso bottom edge (positive Y).
///
/// Dimension rules (front-facing view — Width is left-right, Height is top-to-bottom):
///   ALL parts:
///     NormSize.X = part.Width  / torsoW  (horizontal span on screen)
///     NormSize.Y = part.Height / torsoW  (vertical span on screen)
/// </summary>
public sealed class CreatureBodyLayout
{
    // ── Draw-order base priorities (lower = drawn first = further back) ──
    private const int DrawOrderOrgan        =  0;
    private const int DrawOrderWing         =  5;
    private const int DrawOrderFoot         =  8;
    private const int DrawOrderToe          =  9;
    private const int DrawOrderLowerLeg     = 10;
    private const int DrawOrderUpperLeg     = 11;
    private const int DrawOrderTail         = 12;
    private const int DrawOrderTorso        = 20;
    private const int DrawOrderUpperArm     = 28;
    private const int DrawOrderLowerArm     = 29;
    private const int DrawOrderHand         = 30;
    private const int DrawOrderFinger       = 31;
    private const int DrawOrderHead         = 40;
    private const int DrawOrderEar          = 41;
    private const int DrawOrderNose         = 42;
    private const int DrawOrderEye          = 43;

    private const float LegXSpread = 0.25f;

    public List<LimbLayoutEntry> ComputeLayout(IReadOnlyList<BodyPartComponent> parts)
    {
        if (parts == null || parts.Count == 0)
            return [];

        var torso = parts.FirstOrDefault(p => p.PartType == BodyPartType.Torso && !p.IsSevered);
        if (torso == null)
            return [];

        var result = new List<LimbLayoutEntry>();

        float torsoW = (float)torso.Width;
        if (torsoW <= 0f) torsoW = 0.01f;

        float torsoNormH = (float)torso.Depth / torsoW;

        var severedSet = BuildSeveredSet(parts);

        var byType = parts
            .Where(p => !p.IsSevered && !p.IsOrgan)
            .GroupBy(p => p.PartType)
            .ToDictionary(g => g.Key, g => g.OrderBy(p => p.SideIndex).ToList());

        // ── Torso at Y=0, centre of the figure ────────────────────────────
        float torsoCentreY = 0f;
        float torsoTopY    = torsoCentreY - torsoNormH * 0.5f;
        float torsoBottomY = torsoCentreY + torsoNormH * 0.5f;

        result.Add(new LimbLayoutEntry
        {
            Part = torso,
            RestOffset = new Vector2(0f, torsoCentreY),
            NormSize = new Vector2(1.0f, torsoNormH),
            DrawOrder = DrawOrderTorso,
            ParentPartType = BodyPartType.Torso,
            SideIndex = torso.SideIndex,
            IsOrgan = false,
        });

        // ── Head — above torso (negative Y) ───────────────────────────────
        float headCentreY = LayoutHeads(byType, torsoW, torsoCentreY, torsoNormH, result, severedSet);

        // ── Head sub-parts (ears, nose, antenna, mandible) ────────────────
        LayoutHeadSubParts(byType, parts, torsoW, headCentreY, result, severedSet);

        // ── Legs — chain DOWNWARD from torso bottom ───────────────────────
        LayoutLegsDownward(byType, torsoW, torsoBottomY, result, severedSet);

        // ── Arms — hang DOWNWARD from torso top-side edges ────────────────
        LayoutArmsDownward(byType, torsoW, torsoTopY, torsoNormH, result, severedSet);

        // ── Tail (behind/below torso) ─────────────────────────────────────
        LayoutTail(byType, torsoW, torsoCentreY, torsoNormH, result);

        // ── Wings (extend to either side of torso upper area) ─────────────
        if (byType.TryGetValue(BodyPartType.Wing, out var wings))
            LayoutWings(wings, torsoW, torsoCentreY, torsoNormH, result);

        // ── Organs — deferred until all containers are placed ─────────────
        LayoutOrgansDeferred(parts, torsoW, result);

        return result;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Legs — chain downward from torso bottom
    // ═══════════════════════════════════════════════════════════════════════

    private void LayoutLegsDownward(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float torsoBottomY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        // Upper leg top edge aligns with torso bottom edge, extends DOWN.
        float upperLegBottomY = LayoutUpperLegs(byType, torsoW, torsoBottomY, result, severedSet);

        // Lower leg top edge aligns with upper leg bottom edge, extends DOWN.
        float lowerLegBottomY = LayoutLowerLegs(byType, torsoW, upperLegBottomY, result, severedSet);

        // Foot top edge aligns with lower leg bottom edge, extends DOWN.
        float footBottomY = LayoutFeet(byType, torsoW, lowerLegBottomY, result, severedSet);

        // Toes spread across foot width, extending DOWN from foot bottom.
        LayoutToes(byType, torsoW, result, severedSet, footBottomY);
    }

    private float LayoutUpperLegs(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float attachTopY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.UpperLeg, out var upperLegs) || upperLegs.Count == 0)
            return attachTopY;

        var left  = upperLegs.Where(p => p.SideIndex % 2 == 0).OrderBy(p => p.SideIndex).ToList();
        var right = upperLegs.Where(p => p.SideIndex % 2 != 0).OrderBy(p => p.SideIndex).ToList();

        float normH = upperLegs[0].Height > 0 ? (float)upperLegs[0].Height / torsoW : 0.5f;
        float centreY = attachTopY + normH * 0.5f;

        PlaceLimbColumn(left,  torsoW, result, severedSet, BodyPartType.UpperLeg,
            -LegXSpread, centreY, DrawOrderUpperLeg, BodyPartType.Torso);
        PlaceLimbColumn(right, torsoW, result, severedSet, BodyPartType.UpperLeg,
            +LegXSpread, centreY, DrawOrderUpperLeg, BodyPartType.Torso);

        return centreY + normH * 0.5f;
    }

    private float LayoutLowerLegs(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float attachTopY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.LowerLeg, out var lowerLegs) || lowerLegs.Count == 0)
            return attachTopY;

        var left  = lowerLegs.Where(p => p.SideIndex % 2 == 0).OrderBy(p => p.SideIndex).ToList();
        var right = lowerLegs.Where(p => p.SideIndex % 2 != 0).OrderBy(p => p.SideIndex).ToList();

        float normH = lowerLegs[0].Height > 0 ? (float)lowerLegs[0].Height / torsoW : 0.5f;
        float centreY = attachTopY + normH * 0.5f;

        PlaceLimbColumn(left,  torsoW, result, severedSet, BodyPartType.LowerLeg,
            -LegXSpread, centreY, DrawOrderLowerLeg, BodyPartType.UpperLeg);
        PlaceLimbColumn(right, torsoW, result, severedSet, BodyPartType.LowerLeg,
            +LegXSpread, centreY, DrawOrderLowerLeg, BodyPartType.UpperLeg);

        return centreY + normH * 0.5f;
    }

    private float LayoutFeet(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float attachTopY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.Foot, out var feet) || feet.Count == 0)
            return attachTopY;

        var left  = feet.Where(p => p.SideIndex % 2 == 0).OrderBy(p => p.SideIndex).ToList();
        var right = feet.Where(p => p.SideIndex % 2 != 0).OrderBy(p => p.SideIndex).ToList();

        float normH = feet[0].Height > 0 ? (float)feet[0].Height / torsoW : 0.2f;
        float centreY = attachTopY + normH * 0.5f;

        PlaceLimbColumn(left,  torsoW, result, severedSet, BodyPartType.Foot,
            -LegXSpread, centreY, DrawOrderFoot, BodyPartType.LowerLeg);
        PlaceLimbColumn(right, torsoW, result, severedSet, BodyPartType.Foot,
            +LegXSpread, centreY, DrawOrderFoot, BodyPartType.LowerLeg);

        return centreY + normH * 0.5f;
    }

    private void LayoutToes(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet,
        float footBottomY)
    {
        if (!byType.TryGetValue(BodyPartType.Toe, out var toes) || toes.Count == 0)
            return;
        if (!byType.TryGetValue(BodyPartType.Foot, out var feet) || feet.Count == 0)
            return;

        foreach (var foot in feet)
        {
            if (severedSet.Contains((BodyPartType.Foot, foot.SideIndex)))
                continue;

            float footNormW = (float)foot.Width / torsoW;
            float xSign = foot.SideIndex % 2 == 0 ? -1f : 1f;
            float footCentreX = xSign * LegXSpread;

            var myToes = toes
                .Where(t => t.SideIndex == foot.SideIndex && !severedSet.Contains((BodyPartType.Toe, t.SideIndex)))
                .OrderBy(t => t.SideIndex)
                .ToList();

            if (myToes.Count == 0) continue;

            float toeNormW = (float)myToes[0].Width  / torsoW;
            float toeNormH = (float)myToes[0].Height / torsoW;
            float toeCentreY = footBottomY + toeNormH * 0.5f;

            float spread = footNormW * 0.9f;
            float startX = footCentreX - spread / 2f;

            for (int i = 0; i < myToes.Count; i++)
            {
                float tx = myToes.Count > 1
                    ? startX + spread * i / (myToes.Count - 1)
                    : footCentreX;

                result.Add(new LimbLayoutEntry
                {
                    Part = myToes[i],
                    RestOffset = new Vector2(tx, toeCentreY),
                    NormSize = new Vector2(toeNormW, toeNormH),
                    DrawOrder = DrawOrderToe,
                    ParentPartType = BodyPartType.Foot,
                    SideIndex = myToes[i].SideIndex,
                    IsOrgan = false,
                });
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Arms — hang downward from torso top-side edges
    // ═══════════════════════════════════════════════════════════════════════

    private void LayoutArmsDownward(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float torsoTopY, float torsoNormH,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.UpperArm, out var upperArms) || upperArms.Count == 0)
            return;

        var lowerArms = byType.GetValueOrDefault(BodyPartType.LowerArm, []);
        var hands     = byType.GetValueOrDefault(BodyPartType.Hand,     []);
        var fingers   = byType.GetValueOrDefault(BodyPartType.Finger,   []);

        var left  = upperArms.Where(p => p.SideIndex % 2 == 0).OrderBy(p => p.SideIndex).ToList();
        var right = upperArms.Where(p => p.SideIndex % 2 != 0).OrderBy(p => p.SideIndex).ToList();

        LayoutArmSide(left,  lowerArms, hands, fingers, torsoW, torsoTopY, result, severedSet, isLeft: true);
        LayoutArmSide(right, lowerArms, hands, fingers, torsoW, torsoTopY, result, severedSet, isLeft: false);
    }

    private void LayoutArmSide(
        List<BodyPartComponent> upperArmParts,
        List<BodyPartComponent> lowerArmParts,
        List<BodyPartComponent> handParts,
        List<BodyPartComponent> fingerParts,
        float torsoW, float torsoTopY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet,
        bool isLeft)
    {
        float xSign = isLeft ? -1f : 1f;

        for (int idx = 0; idx < upperArmParts.Count; idx++)
        {
            var ua = upperArmParts[idx];
            int side = ua.SideIndex;
            if (severedSet.Contains((BodyPartType.UpperArm, side))) continue;

            float uaNormW = (float)ua.Width  / torsoW;
            float uaNormH = (float)ua.Height / torsoW;

            // X: just outside the torso edge.
            float armX = xSign * (0.5f + uaNormW * 0.5f);

            // Multiple arms on same side stagger outward.
            if (upperArmParts.Count > 1)
                armX += xSign * idx * uaNormW * 1.1f;

            // Upper arm top aligns with torso top edge; extends DOWNWARD.
            float uaCentreY = torsoTopY + uaNormH * 0.5f;

            result.Add(new LimbLayoutEntry
            {
                Part = ua,
                RestOffset = new Vector2(armX, uaCentreY),
                NormSize = new Vector2(uaNormW, uaNormH),
                DrawOrder = DrawOrderUpperArm,
                ParentPartType = BodyPartType.Torso,
                SideIndex = side,
                IsOrgan = false,
            });

            float currentBottomY = uaCentreY + uaNormH * 0.5f;

            // Lower arm continues DOWNWARD from bottom of upper arm.
            var la = lowerArmParts.FirstOrDefault(p => p.SideIndex == side);
            if (la != null && !severedSet.Contains((BodyPartType.LowerArm, side)))
            {
                float laNormW = (float)la.Width  / torsoW;
                float laNormH = (float)la.Height / torsoW;
                float laCentreY = currentBottomY + laNormH * 0.5f;

                result.Add(new LimbLayoutEntry
                {
                    Part = la,
                    RestOffset = new Vector2(armX, laCentreY),
                    NormSize = new Vector2(laNormW, laNormH),
                    DrawOrder = DrawOrderLowerArm,
                    ParentPartType = BodyPartType.UpperArm,
                    SideIndex = side,
                    IsOrgan = false,
                });

                currentBottomY = laCentreY + laNormH * 0.5f;

                // Hand continues DOWNWARD from lower arm.
                var hand = handParts.FirstOrDefault(p => p.SideIndex == side);
                if (hand != null && !severedSet.Contains((BodyPartType.Hand, side)))
                {
                    float handNormW = (float)hand.Width  / torsoW;
                    float handNormH = (float)hand.Height / torsoW;
                    float handCentreY = currentBottomY + handNormH * 0.5f;

                    result.Add(new LimbLayoutEntry
                    {
                        Part = hand,
                        RestOffset = new Vector2(armX, handCentreY),
                        NormSize = new Vector2(handNormW, handNormH),
                        DrawOrder = DrawOrderHand,
                        ParentPartType = BodyPartType.LowerArm,
                        SideIndex = side,
                        IsOrgan = false,
                    });

                    currentBottomY = handCentreY + handNormH * 0.5f;

                    // Fingers spread across hand width, extending DOWNWARD from hand bottom.
                    var myFingers = fingerParts
                        .Where(f => f.SideIndex == side && !severedSet.Contains((BodyPartType.Finger, f.SideIndex)))
                        .OrderBy(f => f.SideIndex)
                        .ToList();

                    if (myFingers.Count > 0)
                    {
                        float fingerNormW = (float)myFingers[0].Width  / torsoW;
                        float fingerNormH = (float)myFingers[0].Height / torsoW;
                        float fingerCentreY = currentBottomY + fingerNormH * 0.5f;

                        float spread = handNormW * 0.9f;
                        float startX = armX - spread / 2f;

                        for (int f = 0; f < myFingers.Count; f++)
                        {
                            float fx = myFingers.Count > 1
                                ? startX + spread * f / (myFingers.Count - 1)
                                : armX;

                            result.Add(new LimbLayoutEntry
                            {
                                Part = myFingers[f],
                                RestOffset = new Vector2(fx, fingerCentreY),
                                NormSize = new Vector2(fingerNormW, fingerNormH),
                                DrawOrder = DrawOrderFinger,
                                ParentPartType = BodyPartType.Hand,
                                SideIndex = side,
                                IsOrgan = false,
                            });
                        }
                    }
                }
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Tail
    // ═══════════════════════════════════════════════════════════════════════

    private static void LayoutTail(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float torsoCentreY, float torsoNormH,
        List<LimbLayoutEntry> result)
    {
        if (!byType.TryGetValue(BodyPartType.Tail, out var tails))
            return;

        foreach (var tail in tails)
        {
            float tailNormW = (float)tail.Width  / torsoW;
            float tailNormH = (float)tail.Height / torsoW;
            result.Add(new LimbLayoutEntry
            {
                Part = tail,
                RestOffset = new Vector2(0f, torsoCentreY + torsoNormH * 0.5f + tailNormH * 0.5f),
                NormSize = new Vector2(tailNormW, tailNormH),
                DrawOrder = DrawOrderTail,
                ParentPartType = BodyPartType.Torso,
                SideIndex = tail.SideIndex,
                IsOrgan = false,
            });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Wings
    // ═══════════════════════════════════════════════════════════════════════

    private static void LayoutWings(
        List<BodyPartComponent> wings,
        float torsoW, float torsoCentreY, float torsoNormH,
        List<LimbLayoutEntry> result)
    {
        var left  = wings.Where(p => p.SideIndex % 2 == 0).ToList();
        var right = wings.Where(p => p.SideIndex % 2 != 0).ToList();

        float wingY = torsoCentreY - torsoNormH * 0.2f;

        foreach (var wing in left)
        {
            float wNormW = (float)wing.Width  / torsoW;
            float wNormH = (float)wing.Height / torsoW;
            result.Add(new LimbLayoutEntry
            {
                Part = wing,
                RestOffset = new Vector2(-(0.5f + wNormW * 0.5f), wingY),
                NormSize = new Vector2(wNormW, wNormH),
                DrawOrder = DrawOrderWing,
                ParentPartType = BodyPartType.Torso,
                SideIndex = wing.SideIndex,
                IsOrgan = false,
            });
        }

        foreach (var wing in right)
        {
            float wNormW = (float)wing.Width  / torsoW;
            float wNormH = (float)wing.Height / torsoW;
            result.Add(new LimbLayoutEntry
            {
                Part = wing,
                RestOffset = new Vector2(+(0.5f + wNormW * 0.5f), wingY),
                NormSize = new Vector2(wNormW, wNormH),
                DrawOrder = DrawOrderWing,
                ParentPartType = BodyPartType.Torso,
                SideIndex = wing.SideIndex,
                IsOrgan = false,
            });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Head — above torso (negative Y)
    // ═══════════════════════════════════════════════════════════════════════

    private float LayoutHeads(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float torsoCentreY, float torsoNormH,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.Head, out var heads) || heads.Count == 0)
            return torsoCentreY - torsoNormH;

        float torsoTopY = torsoCentreY - torsoNormH * 0.5f;
        float headCentreY = torsoTopY;

        int count = heads.Count;
        for (int i = 0; i < count; i++)
        {
            var head = heads[i];
            if (severedSet.Contains((BodyPartType.Head, head.SideIndex))) continue;

            float headNormW = (float)head.Width / torsoW;
            float headNormH = (float)head.Height / torsoW;

            float xOffset = 0f;
            if (count > 1)
            {
                float spread = 0.7f;
                xOffset = -spread / 2f + spread * i / (count - 1);
            }

            headCentreY = torsoTopY - headNormH * 0.5f;

            result.Add(new LimbLayoutEntry
            {
                Part = head,
                RestOffset = new Vector2(xOffset, headCentreY),
                NormSize = new Vector2(headNormW, headNormH),
                DrawOrder = DrawOrderHead,
                ParentPartType = BodyPartType.Torso,
                SideIndex = head.SideIndex,
                IsOrgan = false,
            });
        }

        return headCentreY;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Head sub-parts (ears, nose, antenna, mandible)
    // ═══════════════════════════════════════════════════════════════════════

    private void LayoutHeadSubParts(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        IReadOnlyList<BodyPartComponent> allParts,
        float torsoW, float headCentreY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (byType.TryGetValue(BodyPartType.Ear, out var ears))
        {
            var leftEars  = ears.Where(p => p.SideIndex % 2 == 0).ToList();
            var rightEars = ears.Where(p => p.SideIndex % 2 != 0).ToList();

            float headNormHalfW = 0.5f;
            if (byType.TryGetValue(BodyPartType.Head, out var heads) && heads.Count > 0)
                headNormHalfW = (float)heads[0].Width / torsoW * 0.5f;

            foreach (var ear in leftEars)
            {
                if (severedSet.Contains((BodyPartType.Ear, ear.SideIndex))) continue;
                float earNormW = (float)ear.Width / torsoW;
                float earNormH = (float)ear.Height / torsoW;
                result.Add(new LimbLayoutEntry
                {
                    Part = ear,
                    RestOffset = new Vector2(-(headNormHalfW + earNormW * 0.5f), headCentreY),
                    NormSize = new Vector2(earNormW, earNormH),
                    DrawOrder = DrawOrderEar,
                    ParentPartType = BodyPartType.Head,
                    SideIndex = ear.SideIndex,
                    IsOrgan = false,
                });
            }

            foreach (var ear in rightEars)
            {
                if (severedSet.Contains((BodyPartType.Ear, ear.SideIndex))) continue;
                float earNormW = (float)ear.Width / torsoW;
                float earNormH = (float)ear.Height / torsoW;
                result.Add(new LimbLayoutEntry
                {
                    Part = ear,
                    RestOffset = new Vector2(+(headNormHalfW + earNormW * 0.5f), headCentreY),
                    NormSize = new Vector2(earNormW, earNormH),
                    DrawOrder = DrawOrderEar,
                    ParentPartType = BodyPartType.Head,
                    SideIndex = ear.SideIndex,
                    IsOrgan = false,
                });
            }
        }

        if (byType.TryGetValue(BodyPartType.Nose, out var noses))
        {
            foreach (var nose in noses)
            {
                if (severedSet.Contains((BodyPartType.Nose, nose.SideIndex))) continue;
                float noseNormW = (float)nose.Width / torsoW;
                float noseNormH = (float)nose.Height / torsoW;

                float headNormHalfH = 0.25f;
                if (byType.TryGetValue(BodyPartType.Head, out var heads) && heads.Count > 0)
                    headNormHalfH = (float)heads[0].Height / torsoW * 0.5f;

                result.Add(new LimbLayoutEntry
                {
                    Part = nose,
                    RestOffset = new Vector2(0f, headCentreY + headNormHalfH + noseNormH * 0.5f),
                    NormSize = new Vector2(noseNormW, noseNormH),
                    DrawOrder = DrawOrderNose,
                    ParentPartType = BodyPartType.Head,
                    SideIndex = nose.SideIndex,
                    IsOrgan = false,
                });
            }
        }

        if (byType.TryGetValue(BodyPartType.Antenna, out var antennae))
        {
            var left  = antennae.Where(p => p.SideIndex % 2 == 0).ToList();
            var right = antennae.Where(p => p.SideIndex % 2 != 0).ToList();
            float headNormHalfW = byType.TryGetValue(BodyPartType.Head, out var hh) && hh.Count > 0
                ? (float)hh[0].Width / torsoW * 0.5f : 0.5f;
            float headTopY = headCentreY - (byType.TryGetValue(BodyPartType.Head, out var hh2) && hh2.Count > 0
                ? (float)hh2[0].Height / torsoW * 0.5f : 0.25f);

            PlaceAntennaOrMandible(left,  torsoW, result, severedSet, BodyPartType.Antenna,
                -headNormHalfW * 0.5f, headTopY, DrawOrderNose, xSign: -1f);
            PlaceAntennaOrMandible(right, torsoW, result, severedSet, BodyPartType.Antenna,
                +headNormHalfW * 0.5f, headTopY, DrawOrderNose, xSign: +1f);
        }

        if (byType.TryGetValue(BodyPartType.Mandible, out var mandibles))
        {
            var left  = mandibles.Where(p => p.SideIndex % 2 == 0).ToList();
            var right = mandibles.Where(p => p.SideIndex % 2 != 0).ToList();
            float headNormHalfW = byType.TryGetValue(BodyPartType.Head, out var hh) && hh.Count > 0
                ? (float)hh[0].Width / torsoW * 0.5f : 0.5f;

            PlaceAntennaOrMandible(left,  torsoW, result, severedSet, BodyPartType.Mandible,
                -headNormHalfW * 0.4f, headCentreY, DrawOrderNose, xSign: -1f);
            PlaceAntennaOrMandible(right, torsoW, result, severedSet, BodyPartType.Mandible,
                +headNormHalfW * 0.4f, headCentreY, DrawOrderNose, xSign: +1f);
        }
    }

    private static void PlaceAntennaOrMandible(
        List<BodyPartComponent> parts, float torsoW,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet,
        BodyPartType type,
        float baseX, float baseY,
        int drawOrder, float xSign)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            if (severedSet.Contains((type, p.SideIndex))) continue;
            float nW = (float)p.Width  / torsoW;
            float nH = (float)p.Height / torsoW;
            result.Add(new LimbLayoutEntry
            {
                Part = p,
                RestOffset = new Vector2(baseX + xSign * i * nW * 1.1f, baseY - nH * 0.5f),
                NormSize = new Vector2(nW, nH),
                DrawOrder = drawOrder,
                ParentPartType = BodyPartType.Head,
                SideIndex = p.SideIndex,
                IsOrgan = false,
            });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Organs (deferred placement)
    // ═══════════════════════════════════════════════════════════════════════

    private static void LayoutOrgansDeferred(
        IReadOnlyList<BodyPartComponent> allParts,
        float torsoW,
        List<LimbLayoutEntry> result)
    {
        var layoutByPartId = result.ToDictionary(e => e.Part.ComponentId.Value);

        foreach (var part in allParts)
        {
            if (!part.IsOrgan || part.IsSevered || !part.ParentBodyPartId.HasValue)
                continue;

            if (!layoutByPartId.TryGetValue(part.ParentBodyPartId.Value, out var containerEntry))
                continue;

            float cNormW = containerEntry.NormSize.X;
            float cNormD = containerEntry.NormSize.Y;

            var (organOffset, organSize) = GetOrganLayout(part.PartType, cNormW, cNormD);

            result.Add(new LimbLayoutEntry
            {
                Part = part,
                RestOffset = containerEntry.RestOffset + organOffset,
                NormSize = organSize,
                DrawOrder = containerEntry.DrawOrder - 1,
                ParentPartType = containerEntry.Part.PartType,
                SideIndex = part.SideIndex,
                IsOrgan = true,
            });
        }
    }

    private static (Vector2 offset, Vector2 size) GetOrganLayout(BodyPartType type, float cW, float cD)
    {
        return type switch
        {
            BodyPartType.Brain =>
                (Vector2.Zero,
                 new Vector2(cW * 0.55f, cD * 0.55f)),

            BodyPartType.Eye =>
                (new Vector2(0f, -cD * 0.3f),
                 new Vector2(cW * 0.25f, cD * 0.15f)),

            BodyPartType.Heart =>
                (new Vector2(0f, -cD * 0.2f),
                 new Vector2(cW * 0.22f, cD * 0.22f)),

            BodyPartType.Lung =>
                (new Vector2(-cW * 0.2f, -cD * 0.15f),
                 new Vector2(cW * 0.22f, cD * 0.28f)),

            BodyPartType.Liver =>
                (new Vector2(+cW * 0.2f, cD * 0.05f),
                 new Vector2(cW * 0.22f, cD * 0.18f)),

            BodyPartType.Kidney =>
                (new Vector2(+cW * 0.2f, cD * 0.25f),
                 new Vector2(cW * 0.14f, cD * 0.18f)),

            BodyPartType.Stomach =>
                (new Vector2(0f, cD * 0.1f),
                 new Vector2(cW * 0.28f, cD * 0.22f)),

            _ =>
                (Vector2.Zero, new Vector2(cW * 0.2f, cD * 0.2f)),
        };
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Shared utility
    // ═══════════════════════════════════════════════════════════════════════

    private static void PlaceLimbColumn(
        List<BodyPartComponent> parts,
        float torsoW,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet,
        BodyPartType partType,
        float centreX, float centreY,
        int drawOrder,
        BodyPartType parentType)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            if (severedSet.Contains((partType, part.SideIndex))) continue;

            float normW = (float)part.Width  / torsoW;
            float normH = (float)part.Height / torsoW;

            float x = centreX + (centreX < 0 ? -1f : 1f) * i * normW * 1.1f;

            result.Add(new LimbLayoutEntry
            {
                Part = part,
                RestOffset = new Vector2(x, centreY),
                NormSize = new Vector2(normW, normH),
                DrawOrder = drawOrder,
                ParentPartType = parentType,
                SideIndex = part.SideIndex,
                IsOrgan = false,
            });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Severed set
    // ═══════════════════════════════════════════════════════════════════════

    private static HashSet<(BodyPartType, int)> BuildSeveredSet(IReadOnlyList<BodyPartComponent> parts)
    {
        var severed = new HashSet<(BodyPartType, int)>();
        foreach (var part in parts)
        {
            if (!part.IsSevered || part.IsOrgan) continue;
            severed.Add((part.PartType, part.SideIndex));
            PropagateChildSeverance(part.PartType, part.SideIndex, severed);
        }
        return severed;
    }

    private static void PropagateChildSeverance(
        BodyPartType parentType, int sideIndex,
        HashSet<(BodyPartType, int)> severed)
    {
        foreach (var childType in LimbHierarchyRules.GetChildTypes(parentType))
        {
            if (severed.Add((childType, sideIndex)))
                PropagateChildSeverance(childType, sideIndex, severed);
        }
    }
}
