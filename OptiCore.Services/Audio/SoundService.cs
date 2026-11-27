using System.Runtime.InteropServices;

namespace OptiCore.Services.Audio;

/// <summary>
/// 이벤트별 사운드 피드백 서비스 (WAV 합성 + winmm.PlaySound 재생).
/// </summary>
/// <remarks>
/// <para>
/// [v3.0.0 — PCM 볼륨 스케일링]
/// Win32 <c>PlaySound</c>는 자체 볼륨 감쇠를 지원하지 않는다.
/// 따라서 합성되는 WAV PCM 16-bit 샘플 데이터에 볼륨 배율을 직접 곱해
/// 진폭을 조정해야 한다. 볼륨이 바뀌면 WAV 캐시를 무효화하고 다음 재생 시
/// 새 배율로 재합성한다.
/// </para>
/// </remarks>
public sealed class SoundService
{
    public enum SoundEvent
    {
        /// <summary>게임 부스트 시작 (상승 톤).</summary>
        Engage,

        /// <summary>게임 부스트 종료 (하강 톤).</summary>
        Disengage,

        /// <summary>위험 알림 (RAM 90% 이상 등).</summary>
        Warning,
    }

    private const int SampleRate = 44100;
    private const short BitsPerSample = 16;
    private const short Channels = 1;

    // ---- winmm.dll PlaySound 플래그 ----
    private const uint SND_MEMORY = 0x0004;
    private const uint SND_NODEFAULT = 0x0002;
    private const uint SND_NOSTOP = 0x0010;
    private const uint SND_ASYNC = 0x0001;

    [DllImport("winmm.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(IntPtr pszSound, IntPtr hmod, uint fdwSound);

    private readonly object _syncRoot = new();
    private readonly Dictionary<SoundEvent, byte[]> _wavCache = new();

    private int _volume = 80;      // 0 ~ 100
    private bool _isMuted;

    // =================================================================
    // 속성
    // =================================================================

    /// <summary>
    /// 마스터 볼륨 (0 ~ 100). 기본 80.
    /// </summary>
    /// <remarks>
    /// [v3.0.0 핵심] 이 값은 다음 재생 시 WAV 합성 단계에서 PCM 샘플 진폭에
    /// 직접 곱해진다. 변경 시 캐시가 무효화되어 새 배율로 재합성된다.
    /// </remarks>
    public int Volume
    {
        get { lock (_syncRoot) return _volume; }
        set
        {
            int clamped = Math.Clamp(value, 0, 100);
            lock (_syncRoot)
            {
                if (_volume == clamped) return;
                _volume = clamped;
                _wavCache.Clear(); // 볼륨 변경 시 캐시 무효화
            }
        }
    }

    /// <summary>
    /// 하위 호환용 마스터 볼륨 (0.0 ~ 1.0).
    /// <see cref="Volume"/>의 0~100 스케일로 위임한다.
    /// </summary>
    public double MasterVolume
    {
        get => Volume / 100.0;
        set => Volume = (int)Math.Round(Math.Clamp(value, 0.0, 1.0) * 100.0);
    }

    /// <summary>음소거 여부. true이면 재생을 건너뛴다.</summary>
    public bool IsMuted
    {
        get { lock (_syncRoot) return _isMuted; }
        set { lock (_syncRoot) _isMuted = value; }
    }

    // =================================================================
    // 재생
    // =================================================================
    /// <summary>지정 이벤트의 사운드를 비동기로 재생한다. 예외를 던지지 않는다.</summary>
    public void Play(SoundEvent soundEvent)
    {
        try
        {
            if (IsMuted) return;

            byte[] wavData = GetOrCreateWav(soundEvent);
            if (wavData is null || wavData.Length == 0) return;

            _ = global::System.Threading.Tasks.Task.Run(() =>
            {
                GCHandle handle = default;
                try
                {
                    handle = GCHandle.Alloc(wavData, GCHandleType.Pinned);
                    IntPtr ptr = handle.AddrOfPinnedObject();
                    PlaySound(ptr, IntPtr.Zero, SND_MEMORY | SND_NODEFAULT | SND_ASYNC);
                }
                catch { /* 사운드 재생 실패는 앱 동작에 영향 없음 */ }
                finally
                {
                    if (handle.IsAllocated) handle.Free();
                }
            });
        }
        catch { /* 무시 */ }
    }

    // =================================================================
    // WAV 합성 (볼륨 반영)
    // =================================================================
    private byte[] GetOrCreateWav(SoundEvent soundEvent)
    {
        lock (_syncRoot)
        {
            if (_wavCache.TryGetValue(soundEvent, out var cached))
            {
                return cached;
            }

            // ★ 볼륨 배율 계산 (0.0 ~ 1.0)
            double volumeFactor = Math.Clamp(_volume / 100.0, 0.0, 1.0);

            byte[] data = soundEvent switch
            {
                SoundEvent.Engage => SynthesizeTone(
                    startFreq: 440.0, endFreq: 880.0, durationMs: 220,
                    envelope: EnvelopeType.SmoothUp, baseAmplitude: 0.5,
                    volumeFactor: volumeFactor),
                SoundEvent.Disengage => SynthesizeTone(
                    startFreq: 660.0, endFreq: 330.0, durationMs: 260,
                    envelope: EnvelopeType.SmoothDown, baseAmplitude: 0.5,
                    volumeFactor: volumeFactor),
                SoundEvent.Warning => SynthesizeTone(
                    startFreq: 880.0, endFreq: 880.0, durationMs: 180,
                    envelope: EnvelopeType.Pulse, baseAmplitude: 0.6,
                    volumeFactor: volumeFactor),
                _ => Array.Empty<byte>(),
            };

            _wavCache[soundEvent] = data;
            return data;
        }
    }

    private enum EnvelopeType { SmoothUp, SmoothDown, Pulse }

    /// <summary>
    /// 사인파 톤을 PCM WAV 바이트로 합성한다. startFreq → endFreq 선형 스윕.
    /// </summary>
    /// <param name="baseAmplitude">기본 진폭 (0.0 ~ 1.0)</param>
    /// <param name="volumeFactor">마스터 볼륨 배율 (0.0 ~ 1.0)</param>
    private static byte[] SynthesizeTone(
        double startFreq, double endFreq, int durationMs,
        EnvelopeType envelope, double baseAmplitude, double volumeFactor)
    {
        int sampleCount = SampleRate * durationMs / 1000;
        short[] samples = new short[sampleCount];

        // 총 진폭 = 기본 진폭 × 마스터 볼륨 배율
        double totalAmplitude = baseAmplitude * volumeFactor;

        // 위상 누적 (선형 주파수 스윕에서 정확한 방식)
        double phase = 0.0;

        for (int i = 0; i < sampleCount; i++)
        {
            double t = (double)i / sampleCount;
            double freq = startFreq + (endFreq - startFreq) * t;
            phase += 2.0 * Math.PI * freq / SampleRate;

            // 엔벨로프
            double env = envelope switch
            {
                EnvelopeType.SmoothUp => Math.Sin(Math.PI * t),
                EnvelopeType.SmoothDown => Math.Sin(Math.PI * t),
                EnvelopeType.Pulse => t < 0.5 ? Math.Sin(Math.PI * t * 2) : 0.0,
                _ => 1.0,
            };

            // ★ 최종 샘플 = sin × 엔벨로프 × 총 진폭 (볼륨 반영)
            double val = Math.Sin(phase) * env * totalAmplitude;
            samples[i] = (short)Math.Clamp(val * short.MaxValue, short.MinValue, short.MaxValue);
        }

        return BuildWavBytes(samples);
    }

    /// <summary>short[] PCM 샘플을 표준 WAV 헤더와 함께 바이트 배열로 만든다.</summary>
    private static byte[] BuildWavBytes(short[] samples)
    {
        int dataSize = samples.Length * sizeof(short);
        int fileSize = 44 + dataSize;

        using var ms = new global::System.IO.MemoryStream(fileSize);
        using var bw = new global::System.IO.BinaryWriter(ms);

        // ---- RIFF 헤더 ----
        bw.Write(new[] { 'R', 'I', 'F', 'F' });
        bw.Write(fileSize - 8);
        bw.Write(new[] { 'W', 'A', 'V', 'E' });

        // ---- fmt 청크 ----
        bw.Write(new[] { 'f', 'm', 't', ' ' });
        bw.Write(16);
        bw.Write((short)1);
        bw.Write(Channels);
        bw.Write(SampleRate);
        bw.Write(SampleRate * Channels * BitsPerSample / 8);
        bw.Write((short)(Channels * BitsPerSample / 8));
        bw.Write(BitsPerSample);

        // ---- data 청크 ----
        bw.Write(new[] { 'd', 'a', 't', 'a' });
        bw.Write(dataSize);
        foreach (var s in samples) bw.Write(s);

        bw.Flush();
        return ms.ToArray();
    }
}