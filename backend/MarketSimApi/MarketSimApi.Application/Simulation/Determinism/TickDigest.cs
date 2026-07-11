using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MarketSimApi.Application.Simulation.Determinism;

// A rolling fingerprint of a market run: every frame is serialised to a canonical
// culture-invariant string and folded into a SHA-256 chain. Two runs of the same seeded scenario
// must produce the same digest — this is the "verifiably identical" mechanism behind fair
// leaderboards, and the golden-master tests pin it in CI.
public sealed class TickDigest
{
    #region - - - Fields - - -

    private byte[] m_ChainedHash = new byte[32];

    #endregion

    #region - - - Properties - - -

    public string Value => Convert.ToHexString(this.m_ChainedHash);

    #endregion

    #region - - - Methods - - -

    public void Append(SessionTick frame)
    {
        var _Canonical = new StringBuilder(4096);
        _Canonical.Append(frame.SimTime.Ticks).Append('|').Append(frame.SpeedLevel).Append('|');

        foreach (var _Instrument in frame.Instruments)
        {
            _Canonical.Append(_Instrument.Symbol).Append(':')
                .Append(_Instrument.LastPrice.ToString(CultureInfo.InvariantCulture)).Append(';');

            foreach (var _Order in _Instrument.NewOrders)
                _Canonical.Append('o').Append(_Order.Id).Append(',').Append(_Order.BotId).Append(',')
                    .Append(_Order.Side).Append(',').Append(_Order.Price.ToString(CultureInfo.InvariantCulture))
                    .Append(',').Append(_Order.Quantity).Append(';');

            foreach (var _Trade in _Instrument.Trades)
                _Canonical.Append('t').Append(_Trade.Price.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(_Trade.Quantity).Append(',').Append(_Trade.AggressorSide).Append(',')
                    .Append(_Trade.ExecutedAt.Ticks).Append(';');

            foreach (var _Level in _Instrument.Bids)
                _Canonical.Append('b').Append(_Level.Price.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(_Level.Quantity).Append(';');

            foreach (var _Level in _Instrument.Asks)
                _Canonical.Append('a').Append(_Level.Price.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(_Level.Quantity).Append(';');

            if (_Instrument.ActiveShock is { } _Shock)
                _Canonical.Append('s').Append(_Shock.Headline).Append(',').Append(_Shock.Direction)
                    .Append(',').Append(_Shock.RemainingSeconds).Append(';');
        }

        var _FrameBytes = Encoding.UTF8.GetBytes(_Canonical.ToString());
        var _Combined = new byte[this.m_ChainedHash.Length + _FrameBytes.Length];
        this.m_ChainedHash.CopyTo(_Combined, 0);
        _FrameBytes.CopyTo(_Combined, this.m_ChainedHash.Length);

        this.m_ChainedHash = SHA256.HashData(_Combined);
    }

    #endregion
}
