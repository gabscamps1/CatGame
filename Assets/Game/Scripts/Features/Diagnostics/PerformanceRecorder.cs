#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Netcode;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;

namespace CatGame.Features.Diagnostics
{
    /// <summary>
    /// Grava FPS, tempos de CPU e GPU, memória, render e as texturas mais pesadas em arquivos CSV ao lado do executável. Só existe em Development Build.
    /// </summary>
    public class PerformanceRecorder : MonoBehaviour
    {
        private enum Phase : byte { OutOfMatch, WaitingStart, Playing, Ending, GameOver }

        /// <summary>
        /// Média e máximo de uma medida.
        /// </summary>
        private struct Stat
        {
            private double sum;
            private int count;

            public double Max { get; private set; }
            public readonly bool HasValue => count > 0;
            public readonly double Average => count > 0 ? sum / count : 0d;

            /// <summary>
            /// Acrescenta um valor à medida.
            /// </summary>
            public void Add(double value)
            {
                sum += value;
                count++;

                if (value > Max)
                    Max = value;
            }
        }

        /// <summary>
        /// Valores acumulados durante um intervalo da gravação.
        /// </summary>
        private struct Totals
        {
            public double duration;
            public int frames;
            public Stat frameTime;
            public Stat mainThread;
            public Stat renderThread;
            public Stat gpu;
            public Stat physics;
            public Stat canvas;
            public Stat gcPerFrame;
            public Stat drawCalls;
            public Stat batches;
            public Stat setPassCalls;
            public Stat fruits;
            public Stat usedMemory;
            public Stat gcMemory;
            public Stat gfxMemory;
            public Stat textureMemory;
            public Stat audioMemory;
            public Stat systemMemory;
        }

        private struct Sample
        {
            public double endTime;
            public Totals totals;
        }

        private struct TextureEntry
        {
            public Texture texture;
            public double megabytes;
        }

        private const string folderName = "PerformanceLogs";
        private const double sampleInterval = 1d;
        private const int initialSampleCapacity = 1800;
        private const int skippedFrames = 3; // Evita medir a própria gravação do arquivo.

        // A lista de texturas é salva quando a memória muda e fica estável, o que separa menu, lobby e partida.
        private const double textureChangeMegabytes = 2d;
        private const double textureStableMegabytes = 0.25d;
        private const int maxListedTextures = 80;

        // Histograma do tempo de frame. A última faixa recebe tudo que passar do limite.
        private const int bucketCount = 5000;
        private const double bucketSize = 0.05d;

        private const double nanosecondsToMilliseconds = 1e-6d;
        private const double bytesToMegabytes = 1d / (1024d * 1024d);
        private const double bytesToKilobytes = 1d / 1024d;

        private readonly int[] bucketFrames = new int[bucketCount];
        private readonly double[] bucketTimes = new double[bucketCount];
        private readonly List<Sample> samples = new(initialSampleCapacity);
        private readonly FrameTiming[] frameTimings = new FrameTiming[1];

        private ProfilerRecorder physicsRecorder;
        private ProfilerRecorder canvasRecorder;
        private ProfilerRecorder gcAllocationRecorder;
        private ProfilerRecorder drawCallsRecorder;
        private ProfilerRecorder batchesRecorder;
        private ProfilerRecorder setPassCallsRecorder;
        private ProfilerRecorder usedMemoryRecorder;
        private ProfilerRecorder gcMemoryRecorder;
        private ProfilerRecorder gfxMemoryRecorder;
        private ProfilerRecorder textureMemoryRecorder;
        private ProfilerRecorder renderTextureMemoryRecorder;
        private ProfilerRecorder audioMemoryRecorder;
        private ProfilerRecorder systemMemoryRecorder;

        private Totals segment;
        private Totals interval;
        private Phase currentPhase;
        private string role;
        private int segmentIndex;
        private int framesToSkip;
        private int startCollections;
        private int lastCollections;
        private int textureListIndex;
        private double lastTextureMemory;
        private double listedTextureMemory;
        private string samplesPath;
        private string summaryPath;
        private string texturesPath;

        /// <summary>
        /// Cria o gravador ao abrir a Development Build.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            // No editor os números não representam o jogo.
            if (Application.isEditor)
                return;

            GameObject recorder = new(nameof(PerformanceRecorder));
            DontDestroyOnLoad(recorder);
            recorder.AddComponent<PerformanceRecorder>();
        }

        /// <summary>
        /// Inicia os contadores e cria os arquivos.
        /// </summary>
        private void Awake()
        {
            if (!TryCreateFiles())
            {
                enabled = false;
                return;
            }

            StartRecorders();
            BeginSegment(GetPhase());
        }

        /// <summary>
        /// Mede o frame e separa a gravação quando a fase da partida muda.
        /// </summary>
        private void Update()
        {
            FrameTimingManager.CaptureFrameTimings();

            Phase phase = GetPhase();

            if (phase != currentPhase)
            {
                EndSegment();
                BeginSegment(phase);
                return;
            }

            if (framesToSkip > 0)
            {
                framesToSkip--;
                IgnoreCollections();
                return;
            }

            lastCollections = GC.CollectionCount(0);
            MeasureFrame();

            if (interval.duration >= sampleInterval)
            {
                EndInterval();
                CheckTextures();
            }
        }

        /// <summary>
        /// Salva o que falta e libera os contadores.
        /// </summary>
        private void OnDestroy()
        {
            if (samplesPath == null)
                return;

            EndSegment();
            StopRecorders();
        }

        #region Measurement

        /// <summary>
        /// Descobre a fase atual da partida.
        /// </summary>
        private static Phase GetPhase()
        {
            GameManager gameManager = GameManager.Instance;

            if (gameManager == null || !gameManager.IsSpawned)
                return Phase.OutOfMatch;

            return gameManager.GetGameState() switch
            {
                GameManager.GameState.Playing => Phase.Playing,
                GameManager.GameState.Ending => Phase.Ending,
                GameManager.GameState.GameOver => Phase.GameOver,
                _ => Phase.WaitingStart
            };
        }

        /// <summary>
        /// Informa se esta máquina é o host, um client ou está fora da rede.
        /// </summary>
        private static string GetRole()
        {
            NetworkManager networkManager = NetworkManager.Singleton;

            if (networkManager == null || !networkManager.IsListening)
                return "Offline";

            return networkManager.IsServer ? "Host" : "Client";
        }

        /// <summary>
        /// Desconta as coletas de lixo que aconteceram fora da medição.
        /// </summary>
        private void IgnoreCollections()
        {
            int collections = GC.CollectionCount(0);
            startCollections += collections - lastCollections;
            lastCollections = collections;
        }

        /// <summary>
        /// Lê as medidas do último frame.
        /// </summary>
        private void MeasureFrame()
        {
            double seconds = Time.unscaledDeltaTime;
            double milliseconds = seconds * 1000d;

            int bucket = Math.Min((int)(milliseconds / bucketSize), bucketCount - 1);
            bucketFrames[bucket]++;
            bucketTimes[bucket] += milliseconds;

            bool hasTiming = FrameTimingManager.GetLatestTimings(1, frameTimings) > 0;

            AddFrame(ref segment, seconds, hasTiming);
            AddFrame(ref interval, seconds, hasTiming);
        }

        /// <summary>
        /// Soma o frame aos valores acumulados.
        /// </summary>
        private void AddFrame(ref Totals totals, double seconds, bool hasTiming)
        {
            totals.duration += seconds;
            totals.frames++;
            totals.frameTime.Add(seconds * 1000d);

            if (hasTiming)
            {
                totals.mainThread.Add(frameTimings[0].cpuMainThreadFrameTime);
                totals.renderThread.Add(frameTimings[0].cpuRenderThreadFrameTime);

                // Zero indica que a placa ainda não devolveu a medida.
                if (frameTimings[0].gpuFrameTime > 0d)
                    totals.gpu.Add(frameTimings[0].gpuFrameTime);
            }

            AddRecorder(ref totals.physics, physicsRecorder, nanosecondsToMilliseconds);
            AddRecorder(ref totals.canvas, canvasRecorder, nanosecondsToMilliseconds);
            AddRecorder(ref totals.gcPerFrame, gcAllocationRecorder, bytesToKilobytes);
            AddRecorder(ref totals.drawCalls, drawCallsRecorder, 1d);
            AddRecorder(ref totals.batches, batchesRecorder, 1d);
            AddRecorder(ref totals.setPassCalls, setPassCallsRecorder, 1d);
            AddRecorder(ref totals.usedMemory, usedMemoryRecorder, bytesToMegabytes);
            AddRecorder(ref totals.gcMemory, gcMemoryRecorder, bytesToMegabytes);
            AddRecorder(ref totals.gfxMemory, gfxMemoryRecorder, bytesToMegabytes);
            AddRecorder(ref totals.textureMemory, textureMemoryRecorder, bytesToMegabytes);
            AddRecorder(ref totals.audioMemory, audioMemoryRecorder, bytesToMegabytes);
            AddRecorder(ref totals.systemMemory, systemMemoryRecorder, bytesToMegabytes);
            totals.fruits.Add(FruitWorld.Active.Count);
        }

        /// <summary>
        /// Soma o último valor do contador, se ele existir nesta build.
        /// </summary>
        private static void AddRecorder(ref Stat stat, ProfilerRecorder recorder, double scale)
        {
            if (recorder.Valid)
                stat.Add(recorder.LastValue * scale);
        }

        /// <summary>
        /// Calcula o FPS médio dos frames mais lentos.
        /// </summary>
        private double GetLowFps(double fraction)
        {
            int target = Math.Max(1, (int)Math.Ceiling(segment.frames * fraction));
            int remaining = target;
            double time = 0d;

            for (int i = bucketCount - 1; i >= 0 && remaining > 0; i--)
            {
                if (bucketFrames[i] == 0)
                    continue;

                int frames = Math.Min(remaining, bucketFrames[i]);
                time += bucketTimes[i] / bucketFrames[i] * frames;
                remaining -= frames;
            }

            return time > 0d ? target * 1000d / time : 0d;
        }

        /// <summary>
        /// Calcula o tempo de frame que não é ultrapassado pela fração informada dos frames.
        /// </summary>
        private double GetPercentile(double fraction)
        {
            int target = Math.Max(1, (int)Math.Ceiling(segment.frames * fraction));
            int count = 0;

            for (int i = 0; i < bucketCount; i++)
            {
                count += bucketFrames[i];

                if (count >= target)
                    return bucketTimes[i] / bucketFrames[i];
            }

            return 0d;
        }

        #endregion

        #region Recorders

        /// <summary>
        /// Inicia os contadores da Unity.
        /// </summary>
        private void StartRecorders()
        {
            List<ProfilerRecorderHandle> handles = new();
            ProfilerRecorderHandle.GetAvailable(handles);

            Dictionary<string, ProfilerRecorderHandle> available = new(handles.Count);

            foreach (ProfilerRecorderHandle handle in handles)
                available[ProfilerRecorderHandle.GetDescription(handle).Name] = handle;

            physicsRecorder = StartRecorder(available, "Physics2D.Simulate");
            canvasRecorder = StartRecorder(available, "UGUI.Rendering.UpdateBatches", "Canvas.BuildBatch");
            gcAllocationRecorder = StartRecorder(available, "GC Allocated In Frame");
            drawCallsRecorder = StartRecorder(available, "Draw Calls Count");
            batchesRecorder = StartRecorder(available, "Batches Count");
            setPassCallsRecorder = StartRecorder(available, "SetPass Calls Count");
            usedMemoryRecorder = StartRecorder(available, "Total Used Memory");
            gcMemoryRecorder = StartRecorder(available, "GC Used Memory");
            gfxMemoryRecorder = StartRecorder(available, "Gfx Used Memory");
            textureMemoryRecorder = StartRecorder(available, "Texture Memory");
            renderTextureMemoryRecorder = StartRecorder(available, "Render Textures Bytes");
            audioMemoryRecorder = StartRecorder(available, "Audio Used Memory");
            systemMemoryRecorder = StartRecorder(available, "System Used Memory");
        }

        /// <summary>
        /// Inicia o primeiro contador da lista que existir nesta build.
        /// </summary>
        private static ProfilerRecorder StartRecorder(Dictionary<string, ProfilerRecorderHandle> available, params string[] names)
        {
            foreach (string name in names)
            {
                if (!available.TryGetValue(name, out ProfilerRecorderHandle handle))
                    continue;

                ProfilerRecorder recorder = new(handle);
                recorder.Start();
                return recorder;
            }

            Core.Logger.LogWarning($"[PerformanceRecorder] Contador não encontrado {names[0]}");
            return default;
        }

        /// <summary>
        /// Libera os contadores da Unity.
        /// </summary>
        private void StopRecorders()
        {
            physicsRecorder.Dispose();
            canvasRecorder.Dispose();
            gcAllocationRecorder.Dispose();
            drawCallsRecorder.Dispose();
            batchesRecorder.Dispose();
            setPassCallsRecorder.Dispose();
            usedMemoryRecorder.Dispose();
            gcMemoryRecorder.Dispose();
            gfxMemoryRecorder.Dispose();
            textureMemoryRecorder.Dispose();
            renderTextureMemoryRecorder.Dispose();
            audioMemoryRecorder.Dispose();
            systemMemoryRecorder.Dispose();
        }

        #endregion

        #region Segments

        /// <summary>
        /// Começa a medir uma nova fase.
        /// </summary>
        private void BeginSegment(Phase phase)
        {
            currentPhase = phase;
            role = GetRole();
            segmentIndex++;
            segment = default;
            interval = default;
            samples.Clear();
            Array.Clear(bucketFrames, 0, bucketCount);
            Array.Clear(bucketTimes, 0, bucketCount);
            framesToSkip = skippedFrames;
            startCollections = GC.CollectionCount(0);
            lastCollections = startCollections;
        }

        /// <summary>
        /// Guarda o último intervalo. A escrita espera o fim da fase para não atrapalhar a medição.
        /// </summary>
        private void EndInterval()
        {
            samples.Add(new Sample { endTime = segment.duration, totals = interval });
            interval = default;
        }

        /// <summary>
        /// Salva a fase que terminou.
        /// </summary>
        private void EndSegment()
        {
            if (segment.frames == 0)
                return;

            if (interval.frames > 0)
                EndInterval();

            int collections = GC.CollectionCount(0) - startCollections;

            try
            {
                WriteSamples();
                WriteSummary(collections);
            }
            catch (Exception exception)
            {
                Core.Logger.LogError($"[PerformanceRecorder] Não foi possível salvar. {exception.Message}");
            }
        }

        #endregion

        #region Textures

        /// <summary>
        /// Salva a lista de texturas quando a memória mudou e já parou de variar.
        /// </summary>
        private void CheckTextures()
        {
            if (!textureMemoryRecorder.Valid)
                return;

            double memory = textureMemoryRecorder.LastValue * bytesToMegabytes;
            bool isStable = Math.Abs(memory - lastTextureMemory) <= textureStableMegabytes;
            bool hasChanged = Math.Abs(memory - listedTextureMemory) >= textureChangeMegabytes;
            lastTextureMemory = memory;

            if (!isStable || !hasChanged)
                return;

            listedTextureMemory = memory;

            try
            {
                WriteTextures(memory);
            }
            catch (Exception exception)
            {
                Core.Logger.LogError($"[PerformanceRecorder] Não foi possível salvar as texturas. {exception.Message}");
            }

            // A busca trava o jogo por um instante e não pode entrar na medição.
            framesToSkip = skippedFrames;
        }

        /// <summary>
        /// Acrescenta ao arquivo as texturas mais pesadas que estão na memória.
        /// </summary>
        private void WriteTextures(double totalMegabytes)
        {
            Texture[] textures = Resources.FindObjectsOfTypeAll<Texture>();
            List<TextureEntry> entries = new(textures.Length);
            double foundMegabytes = 0d;

            foreach (Texture texture in textures)
            {
                double megabytes = Profiler.GetRuntimeMemorySizeLong(texture) * bytesToMegabytes;
                foundMegabytes += megabytes;
                entries.Add(new TextureEntry { texture = texture, megabytes = megabytes });
            }

            entries.Sort((first, second) => second.megabytes.CompareTo(first.megabytes));
            textureListIndex++;

            StringBuilder header = new();
            header.Append(textureListIndex).Append(',').Append(segmentIndex).Append(',').Append(currentPhase).Append(',').Append(GetRole());
            AppendNumber(header, segment.duration);
            header.Append(',').Append(Screen.width).Append(',').Append(Screen.height).Append(',').Append(Screen.fullScreenMode);
            AppendNumber(header, totalMegabytes);

            if (renderTextureMemoryRecorder.Valid)
                AppendNumber(header, renderTextureMemoryRecorder.LastValue * bytesToMegabytes);
            else
                header.Append(',');

            AppendNumber(header, foundMegabytes);
            header.Append(',').Append(entries.Count);

            string prefix = header.ToString();
            int count = Math.Min(entries.Count, maxListedTextures);
            StringBuilder builder = new();

            for (int i = 0; i < count; i++)
            {
                builder.Append(prefix);
                AppendTexture(builder, entries[i]);
                builder.Append('\n');
            }

            File.AppendAllText(texturesPath, builder.ToString());
        }

        /// <summary>
        /// Escreve o nome, o tamanho e o formato de uma textura.
        /// </summary>
        private static void AppendTexture(StringBuilder builder, in TextureEntry entry)
        {
            Texture texture = entry.texture;

            builder.Append(",\"").Append(texture.name.Replace("\"", "\"\"")).Append("\",").Append(texture.GetType().Name);
            builder.Append(',').Append(texture.width).Append(',').Append(texture.height).Append(',').Append(texture.graphicsFormat);

            if (texture is RenderTexture renderTexture)
                builder.Append(',').Append(renderTexture.depth).Append(',').Append(renderTexture.antiAliasing);
            else
                builder.Append(",,");

            builder.Append(',').Append(texture.mipmapCount).Append(',').Append(texture.isReadable ? 1 : 0);
            AppendNumber(builder, entry.megabytes);
        }

        #endregion

        #region Files

        /// <summary>
        /// Cria a pasta e os arquivos com os dados do computador e os cabeçalhos.
        /// </summary>
        private bool TryCreateFiles()
        {
            try
            {
                string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), folderName);
                Directory.CreateDirectory(folder);

                string date = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                string samplesFile = Path.Combine(folder, $"{date}_samples.csv");
                string summaryFile = Path.Combine(folder, $"{date}_summary.csv");
                string texturesFile = Path.Combine(folder, $"{date}_textures.csv");

                const string measures = "frames,avgFps,avgFrameMs,maxFrameMs,mainThreadMs,renderThreadMs,gpuMs,gpuMaxMs,physicsMs,canvasMs,"
                    + "gcKbPerFrame,gcMaxKb,drawCalls,batches,setPassCalls,fruitsAvg,fruitsMax,usedMb,usedMaxMb,gcMb,gfxMb,textureMb,audioMb,systemMb,systemMaxMb";

                File.WriteAllText(samplesFile, $"segment,phase,role,timeSeconds,{measures}\n");
                File.WriteAllText(summaryFile, $"{GetComputerInfo()}\nsegment,phase,role,width,height,windowMode,vSync,targetFps,durationSeconds,"
                    + $"{measures},low1PercentFps,low01PercentFps,medianMs,p95Ms,p99Ms,gcCollections\n");

                File.WriteAllText(texturesFile, "list,segment,phase,role,timeSeconds,screenWidth,screenHeight,windowMode,textureMb,renderTexturesMb,foundMb,foundCount,"
                    + "name,type,width,height,format,depthBits,antiAliasing,mips,readable,megabytes\n");

                samplesPath = samplesFile;
                summaryPath = summaryFile;
                texturesPath = texturesFile;
                Core.Logger.Log($"[PerformanceRecorder] Gravando em {folder}");
                return true;
            }
            catch (Exception exception)
            {
                Core.Logger.LogError($"[PerformanceRecorder] Não foi possível criar os arquivos. {exception.Message}");
                return false;
            }
        }

        /// <summary>
        /// Descreve o computador e a build usados na medição.
        /// </summary>
        private static string GetComputerInfo()
        {
#if ENABLE_IL2CPP
            const string backend = "IL2CPP";
#else
            const string backend = "Mono";
#endif
            return $"# {Application.version} | Unity {Application.unityVersion} | {backend} | {SystemInfo.operatingSystem}"
                + $" | {SystemInfo.processorType} | {SystemInfo.systemMemorySize} MB RAM"
                + $" | {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize} MB | {SystemInfo.graphicsDeviceType}";
        }

        /// <summary>
        /// Acrescenta ao arquivo uma linha por segundo da fase.
        /// </summary>
        private void WriteSamples()
        {
            StringBuilder builder = new();

            foreach (Sample sample in samples)
            {
                builder.Append(segmentIndex).Append(',').Append(currentPhase).Append(',').Append(role);
                AppendNumber(builder, sample.endTime);
                AppendTotals(builder, sample.totals);
                builder.Append('\n');
            }

            File.AppendAllText(samplesPath, builder.ToString());
        }

        /// <summary>
        /// Acrescenta ao arquivo o resumo da fase.
        /// </summary>
        private void WriteSummary(int collections)
        {
            StringBuilder builder = new();

            builder.Append(segmentIndex).Append(',').Append(currentPhase).Append(',').Append(role);
            builder.Append(',').Append(Screen.width).Append(',').Append(Screen.height).Append(',').Append(Screen.fullScreenMode);
            builder.Append(',').Append(QualitySettings.vSyncCount).Append(',').Append(Application.targetFrameRate);
            AppendNumber(builder, segment.duration);
            AppendTotals(builder, segment);
            AppendNumber(builder, GetLowFps(0.01d));
            AppendNumber(builder, GetLowFps(0.001d));
            AppendNumber(builder, GetPercentile(0.5d));
            AppendNumber(builder, GetPercentile(0.95d));
            AppendNumber(builder, GetPercentile(0.99d));
            builder.Append(',').Append(collections).Append('\n');

            File.AppendAllText(summaryPath, builder.ToString());
        }

        /// <summary>
        /// Escreve as medidas na mesma ordem do cabeçalho.
        /// </summary>
        private static void AppendTotals(StringBuilder builder, in Totals totals)
        {
            builder.Append(',').Append(totals.frames);
            AppendNumber(builder, totals.duration > 0d ? totals.frames / totals.duration : 0d);
            AppendAverage(builder, totals.frameTime);
            AppendMax(builder, totals.frameTime);
            AppendAverage(builder, totals.mainThread);
            AppendAverage(builder, totals.renderThread);
            AppendAverage(builder, totals.gpu);
            AppendMax(builder, totals.gpu);
            AppendAverage(builder, totals.physics);
            AppendAverage(builder, totals.canvas);
            AppendAverage(builder, totals.gcPerFrame);
            AppendMax(builder, totals.gcPerFrame);
            AppendAverage(builder, totals.drawCalls);
            AppendAverage(builder, totals.batches);
            AppendAverage(builder, totals.setPassCalls);
            AppendAverage(builder, totals.fruits);
            AppendMax(builder, totals.fruits);
            AppendAverage(builder, totals.usedMemory);
            AppendMax(builder, totals.usedMemory);
            AppendAverage(builder, totals.gcMemory);
            AppendAverage(builder, totals.gfxMemory);
            AppendAverage(builder, totals.textureMemory);
            AppendAverage(builder, totals.audioMemory);
            AppendAverage(builder, totals.systemMemory);
            AppendMax(builder, totals.systemMemory);
        }

        /// <summary>
        /// Escreve a média ou deixa a coluna vazia quando não houve medida.
        /// </summary>
        private static void AppendAverage(StringBuilder builder, in Stat stat)
        {
            if (stat.HasValue)
                AppendNumber(builder, stat.Average);
            else
                builder.Append(',');
        }

        /// <summary>
        /// Escreve o máximo ou deixa a coluna vazia quando não houve medida.
        /// </summary>
        private static void AppendMax(StringBuilder builder, in Stat stat)
        {
            if (stat.HasValue)
                AppendNumber(builder, stat.Max);
            else
                builder.Append(',');
        }

        /// <summary>
        /// Escreve o número com ponto decimal em qualquer idioma do Windows.
        /// </summary>
        private static void AppendNumber(StringBuilder builder, double value)
        {
            builder.Append(',').Append(value.ToString("0.###", CultureInfo.InvariantCulture));
        }

        #endregion
    }
}
#endif
