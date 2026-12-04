using UnityEngine;
using UnityEngine.UIElements;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private sealed class DesktopItem
        {
            public readonly VisualElement Surface = new VisualElement { pickingMode = PickingMode.Ignore };
            public Label Label;
        }

        private struct DesktopDraw
        {
            public Rect Bounds;
            public Rect Clip;
            public Color Color;
            public Texture2D Texture;
            public string Text;
            public Font Font;
            public FontStyle FontStyle;
            public TextAnchor Alignment;
            public int FontSize;
            public Vector4 Padding;
            public bool Wrap;
        }

        private bool DesktopDrawBounds(Rect bounds, out Rect full, out Rect clip)
        {
            full = bounds;
            full.position += desktopScrollOffset;
            Rect viewport = desktopScrollViewport.width > 0 ? desktopScrollViewport : desktopClip;
            clip = Rect.MinMaxRect(Mathf.Max(full.xMin, viewport.xMin), Mathf.Max(full.yMin, viewport.yMin),
                Mathf.Min(full.xMax, viewport.xMax), Mathf.Min(full.yMax, viewport.yMax));
            return clip.width > 0 && clip.height > 0;
        }

        private void DesktopFill(Rect bounds, Color color)
        {
            if (DesktopDrawBounds(bounds, out _, out Rect clip))
                desktopDraws.Add(new DesktopDraw { Bounds = clip, Clip = clip, Color = color });
        }

        private void DesktopImage(Rect bounds, Texture2D texture)
        {
            if (DesktopDrawBounds(bounds, out Rect full, out Rect clip))
                desktopDraws.Add(new DesktopDraw { Bounds = full, Clip = clip, Texture = texture });
        }

        private void DesktopLabel(Rect bounds, string text, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text) || !DesktopDrawBounds(bounds, out Rect full, out Rect clip))
                return;
            desktopDraws.Add(new DesktopDraw
            {
                Bounds = full, Clip = clip, Text = text, Color = style.normal.textColor,
                Font = style.font != null ? style.font : desktopText.font, FontStyle = style.fontStyle,
                Alignment = style.alignment, FontSize = style.fontSize, Wrap = style.wordWrap,
                Padding = new Vector4(style.padding.left, style.padding.top, style.padding.right, style.padding.bottom)
            });
        }

        private void ApplyDesktopDraws()
        {
            if (!desktopDrawsReady)
                return;
            desktopDrawsReady = false;
            for (int index = 0; index < desktopDraws.Count; index++)
            {
                if (index == desktopElements.Count)
                {
                    var newItem = new DesktopItem();
                    newItem.Surface.style.position = Position.Absolute;
                    desktopCanvas.Add(newItem.Surface);
                    desktopElements.Add(newItem);
                }

                DesktopDraw draw = desktopDraws[index];
                DesktopItem item = desktopElements[index];
                IStyle surface = item.Surface.style;
                surface.visibility = Visibility.Visible;
                surface.left = draw.Clip.x;
                surface.top = draw.Clip.y;
                surface.width = draw.Clip.width;
                surface.height = draw.Clip.height;
                surface.backgroundImage = draw.Texture != null ? new StyleBackground(draw.Texture) : StyleKeyword.None;
                surface.backgroundColor = draw.Text == null && draw.Texture == null ? draw.Color : Color.clear;

                if (draw.Text == null)
                {
                    if (item.Label != null)
                        item.Label.style.visibility = Visibility.Hidden;
                    continue;
                }

                if (item.Label == null)
                {
                    item.Label = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
                    item.Label.style.position = Position.Absolute;
                    item.Label.style.marginLeft = item.Label.style.marginRight = 0;
                    item.Label.style.marginTop = item.Label.style.marginBottom = 0;
                    item.Surface.Add(item.Label);
                }

                Label label = item.Label;
                label.text = draw.Text;
                IStyle style = label.style;
                style.visibility = Visibility.Visible;
                style.left = draw.Bounds.x - draw.Clip.x;
                style.top = draw.Bounds.y - draw.Clip.y;
                style.width = draw.Bounds.width;
                style.height = draw.Bounds.height;
                style.unityFont = draw.Font;
                style.fontSize = draw.FontSize;
                style.unityFontStyleAndWeight = draw.FontStyle;
                style.unityTextAlign = draw.Alignment;
                style.color = draw.Color;
                style.whiteSpace = draw.Wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
                style.textOverflow = TextOverflow.Clip;
                style.paddingLeft = draw.Padding.x;
                style.paddingTop = draw.Padding.y;
                style.paddingRight = draw.Padding.z;
                style.paddingBottom = draw.Padding.w;
                surface.overflow = draw.Bounds == draw.Clip ? Overflow.Visible : Overflow.Hidden;
            }

            for (int index = desktopDraws.Count; index < desktopElements.Count; index++)
            {
                DesktopItem item = desktopElements[index];
                item.Surface.style.visibility = Visibility.Hidden;
                if (item.Label != null)
                    item.Label.style.visibility = Visibility.Hidden;
            }
        }

        private bool DesktopContainsPointer(Rect bounds)
        {
            Vector2 pointer = Event.current.mousePosition;
            bounds.position += desktopScrollOffset;
            Rect viewport = desktopScrollViewport.width > 0 ? desktopScrollViewport : desktopClip;
            return bounds.Contains(pointer) && viewport.Contains(pointer);
        }

        private bool DesktopHit(Rect bounds)
        {
            if (!GUI.enabled || !computerOpen)
                return false;

            Event input = Event.current;
            if (!DesktopContainsPointer(bounds))
                return false;
            bounds.position += desktopScrollOffset;
            if (input.type == EventType.MouseDown && input.button == 0)
            {
                desktopClickTarget = bounds;
                input.Use();
            }
            else if (input.type == EventType.MouseUp && input.button == 0 && desktopClickTarget == bounds)
            {
                input.Use();
                return true;
            }
            return false;
        }

        private const float DesktopScrollbarWidth = 16;

        private Vector2 BeginDesktopScroll(Rect viewport, Vector2 position, Rect content)
        {
            Event input = Event.current;
            float limit = Mathf.Max(0, content.height - viewport.height);
            position = new Vector2(0, Mathf.Clamp(position.y, 0, limit));
            if (limit > 0 && viewport.height > 33)
            {
                const float barWidth = DesktopScrollbarWidth;
                var bar = new Rect(viewport.xMax - barWidth, viewport.y, barWidth, viewport.height);
                var up = new Rect(bar.x, bar.y, barWidth, barWidth);
                var down = new Rect(bar.x, bar.yMax - barWidth, barWidth, barWidth);
                var track = new Rect(bar.x, up.yMax, barWidth, down.y - up.yMax);
                float thumbHeight = Mathf.Clamp(track.height * viewport.height / content.height,
                    Mathf.Min(18, track.height - 1), track.height - 1);
                float range = track.height - thumbHeight;
                if (DesktopButton(up, "▲", DeskSurface))
                    position.y = Mathf.Max(0, position.y - 27);
                if (DesktopButton(down, "▼", DeskSurface))
                    position.y = Mathf.Min(limit, position.y + 27);
                if (computerOpen && input.type == EventType.ScrollWheel && viewport.Contains(input.mousePosition))
                {
                    position.y = Mathf.Clamp(position.y + input.delta.y * 24, 0, limit);
                    input.Use();
                }
                if (computerOpen && input.type == EventType.MouseDown && input.button == 0 && track.Contains(input.mousePosition))
                {
                    desktopScrollDrag = viewport;
                    position.y = Mathf.Clamp01((input.mousePosition.y - track.y - thumbHeight * .5f) / range) * limit;
                    input.Use();
                }
                if (desktopScrollDrag == viewport && input.type == EventType.MouseDrag)
                {
                    position.y = Mathf.Clamp01((input.mousePosition.y - track.y - thumbHeight * .5f) / range) * limit;
                    input.Use();
                }
                Fill(track, DesktopShadow);
                var thumb = new Rect(bar.x, track.y + range * position.y / limit, barWidth, thumbHeight);
                Fill(thumb, DesktopFace);
                DesktopEdge(thumb, false);
                viewport.width -= barWidth;
            }

            desktopScrollViewport = viewport;
            desktopScrollOffset = viewport.position - position;
            return position;
        }

        private void EndDesktopScroll()
        {
            desktopScrollViewport = default;
            desktopScrollOffset = default;
        }
    }
}
