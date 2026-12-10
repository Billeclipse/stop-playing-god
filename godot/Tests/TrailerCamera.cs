using Godot;

namespace StopPlayingGod.Tests;

/// <summary>
/// The trailer's camera moves (D96): eases the <see cref="CameraRig"/> from where it is to a point and an art zoom over
/// a number of frames (zoom eased on a log scale, so 2× → 3× feels like 1× → 1.5×), then keeps following that point if
/// it moves (a walking villager). Driven once per frame by <see cref="Trailer"/>; the rig's clamp keeps the view on the
/// valley. Presentation only.
/// </summary>
public sealed class TrailerCamera
{
    private readonly CameraRig _rig;
    private readonly float _worldPerArtPixel;
    private readonly Vector2 _valleyCentre;
    private Vector2 _from;
    private float _fromZoom;
    private Func<Vector2> _to;
    private float _toZoom;
    private int _frames;
    private int _frame;

    public TrailerCamera(CameraRig rig, float worldPerArtPixel)
    {
        _rig = rig;
        _worldPerArtPixel = worldPerArtPixel;
        _valleyCentre = rig.TargetPosition;
        _to = () => _valleyCentre;
        _toZoom = rig.DefaultZoom();
        _from = _valleyCentre;
        _fromZoom = _toZoom;
    }

    /// <summary>True while a move is under way (the hold starts when it is done).</summary>
    public bool Moving => _frame < _frames;

    /// <summary>Eases to <paramref name="target"/> at <paramref name="artZoom"/>× over <paramref name="frames"/> frames (0 = cut).</summary>
    public void MoveTo(Func<Vector2> target, float artZoom, int frames) => Begin(target, artZoom / _worldPerArtPixel, frames);

    /// <summary>Eases back to the default view of the whole valley.</summary>
    public void Fit(int frames) => Begin(() => _valleyCentre, _rig.DefaultZoom(), frames);

    public void Update()
    {
        Vector2 position;
        float zoom;
        if (_frame < _frames)
        {
            _frame++;
            var t = _frame / (float)_frames;
            var s = t * t * (3 - (2 * t));
            position = _from.Lerp(_to(), s);
            zoom = Mathf.Exp(Mathf.Lerp(Mathf.Log(_fromZoom), Mathf.Log(_toZoom), s));
        }
        else
        {
            position = _rig.Position.Lerp(_to(), 0.12f);
            zoom = _toZoom;
        }

        _rig.LookAt(position, zoom);
    }

    private void Begin(Func<Vector2> target, float zoom, int frames)
    {
        _from = _rig.Position;
        _fromZoom = _rig.Zoom.X;
        _to = target;
        _toZoom = zoom;
        _frames = Math.Max(0, frames);
        _frame = 0;
        if (_frames == 0)
        {
            _from = target();
            _fromZoom = zoom;
            _rig.LookAt(_from, zoom);
        }
    }
}
