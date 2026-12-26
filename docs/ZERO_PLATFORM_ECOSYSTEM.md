# 🌌 ZeroPlatform Ecosystem: The Sovereign .NET Industrial Automation Suite

> **Architectural Standard**: 100% Pure C#, Zero External Dependencies, Zero Commercial Licenses, Multi-Targeting across `.NET 8.0+`, `.NET Framework 4.6.2+`, and `.NET Standard 2.0`.
>
> ⚠️ **STRATEGIC GOVERNANCE STATUS**: Active upgrades on **Tier 1 through Tier 5 are TEMPORARILY PAUSED (STABILIZATION FREEZE)**. All core engineering resources are dedicated to hardening and zero-allocation optimization of **Tier 0 Foundation (`ZeroPrimitives` & `ZeroConcurrency`)**.

The **ZeroPlatform** is a comprehensive, modular software suite engineered for mission-critical industrial automation, computer vision, digital signal processing (DSP), edge AI inference, high-speed time-series persistence, and hardware-accelerated HMI/SCADA visual studio controls.

---

## 🏛 Ecosystem Architecture (6-Tier Strict DAG)

```mermaid
graph TD
    classDef l0 fill:#0f172a,stroke:#38bdf8,stroke-width:2px,color:#fff;
    classDef l1 fill:#1e293b,stroke:#818cf8,stroke-width:2px,color:#fff;
    classDef l2 fill:#14532d,stroke:#4ade80,stroke-width:2px,color:#fff;
    classDef l3 fill:#701a75,stroke:#f472b6,stroke-width:2px,color:#fff;
    classDef l4 fill:#7c2d12,stroke:#fb923c,stroke-width:2px,color:#fff;
    classDef l5 fill:#831843,stroke:#f43f5e,stroke-width:2px,color:#fff;

    subgraph L5 ["Tier 5: Presentation & Orchestration (User Layer)"]
        ZeroUI["🖥️ ZeroUI<br/><i>Virtual Grid, HMI Controls & WPF</i>"]:::l5
        ZeroUIReact["⚛️ ZeroUI.React<br/><i>Web HMI & Connected Clusters</i>"]:::l5
        ZeroPipeline["🔗 ZeroPipeline<br/><i>DAG Engine, Metrology & Canvas</i>"]:::l5
        ZeroReports["🖨️ ZeroReports<br/><i>PDF & Thermal Barcode Labels</i>"]:::l5
        ZeroDocuments["📄 ZeroDocuments<br/><i>Pure C# Excel & CSV Engine</i>"]:::l5
        ZeroAgent["🤖 ZeroAgent<br/><i>ReAct Loop, Memory & Swarm</i>"]:::l5
        ZeroPrompt["📝 ZeroPrompt<br/><i>PDA Grammar & Logit Masks</i>"]:::l5
    end

    subgraph L4 ["Tier 4: Graphics, 3D & Digital Twin (GPU Rendering)"]
        ZeroGraphics["🎨 ZeroGraphics<br/><i>RHI, Interception, Waveform & Vision</i>"]:::l4
        ZeroCharts["📈 ZeroCharts<br/><i>Direct2D Telemetry Graphs</i>"]:::l4
        ZeroTwin3D["🏢 ZeroTwin3D<br/><i>3D Digital Twin, glTF & OBJ</i>"]:::l4
        Zero3D["📐 Zero3D<br/><i>3D Mathematics, Mesh & Cameras</i>"]:::l4
    end

    subgraph L3 ["Tier 3: Perception, Vision & Intelligence (Signal & AI)"]
        ZeroVideo["📹 ZeroVideo<br/><i>RTSP, RTP, MJPEG & H.264 Scanner</i>"]:::l3
        ZeroInference["🧠 ZeroInference<br/><i>ONNX Parser, Int8 & YOLO Decoders</i>"]:::l3
        ZeroNeural["⚡ ZeroNeural<br/><i>Autograd Tape & Layer Training</i>"]:::l3
        ZeroOcr["🔍 ZeroOcr<br/><i>AVX2 SIMD, Morphology & WinRT OCR</i>"]:::l3
        ZeroSignal["📡 ZeroSignal<br/><i>FFT, STFT, FiltFilt & EKF</i>"]:::l3
        ZeroAudio["🔊 ZeroAudio<br/><i>WAV/PCM Codec, DMA Audio Buffer</i>"]:::l3
        ZeroAudioVisual["🎙️ ZeroAudioVisual<br/><i>Beamforming & Acoustic Vision</i>"]:::l3
        ZeroGeometry["📐 ZeroGeometry<br/><i>ICP PointCloud, KdTree & Polygons</i>"]:::l3
        ZeroScan3D["🛰️ ZeroScan3D<br/><i>Visual SLAM, TSDF & Marching Cubes</i>"]:::l3
        ZeroMotion["🤖 ZeroMotion<br/><i>Kinematics, S-Curve & URDF</i>"]:::l3
        ZeroTokenizer["🔤 ZeroTokenizer<br/><i>BPE, Tiktoken & Knapsack Budget</i>"]:::l3
        ZeroLlm["🧠 ZeroLlm<br/><i>SLM Runtime, GGUF & Paged KV</i>"]:::l3
    end

    subgraph L2 ["Tier 2: Transport & Storage (Data & Comm Pipelines)"]
        ZeroNetwork["🌍 ZeroNetwork<br/><i>CIDR Math, ARP & Micro-HTTP</i>"]:::l2
        ZeroComm["🔌 ZeroComm<br/><i>Modbus TCP/RTU, MC 3E & FINS</i>"]:::l2
        ZeroBus["🚌 ZeroBus<br/><i>CANopen & EtherCAT Master</i>"]:::l2
        ZeroIoT["🌐 ZeroIoT<br/><i>MQTT & OPC UA Bridge</i>"]:::l2
        ZeroRfid["🏷️ ZeroRfid<br/><i>EPC Gen2 / ISO 18000-6C Suite</i>"]:::l2
        ZeroStorage["💾 ZeroStorage<br/><i>Gorilla XOR TSDB & WAL</i>"]:::l2
        ZeroData["📊 ZeroData<br/><i>Columnar DataFrame & Arrow IPC</i>"]:::l2
        ZeroVector["📐 ZeroVector<br/><i>Embedded Vector DB & HNSW</i>"]:::l2
    end

    subgraph L1 ["Tier 1: Compute & System (Hardware & Numerics)"]
        ZeroSystem["🖥️ ZeroSystem<br/><i>Hardware Telemetry & Win32 Native</i>"]:::l1
        ZeroCompression["🗜️ ZeroCompression<br/><i>Multi-Codec, Gorilla & AEAD</i>"]:::l1
        ZeroTensor["🧱 ZeroTensor<br/><i>N-D Strided Tensors & BLAS</i>"]:::l1
        ZeroCompute["⚙️ ZeroCompute<br/><i>Direct3D 11 Compute & CPU SIMD</i>"]:::l1
        ZeroAsset["📦 ZeroAsset<br/><i>DAM, Variants & Curation</i>"]:::l1
    end

    subgraph L0 ["Tier 0: Core Foundation (The Bedrock)"]
        ZeroPrimitives["⚡ ZeroPrimitives<br/><i>Fast Parsing, CRC32C & Mapper</i>"]:::l0
        ZeroConcurrency["🔄 ZeroConcurrency<br/><i>Lock-Free Buffers, Channels & Workers</i>"]:::l0
        ZeroSecurity["🔐 ZeroSecurity<br/><i>BLAKE3, ChaCha20 & X25519</i>"]:::l0
        ZeroText["📝 ZeroText<br/><i>Fast Regex, KMP & Text Normalizer</i>"]:::l0
    end

    L5 --> L4 & L3 & L2 & L1 & L0
    L4 --> L3 & L1 & L0
    L3 --> L2 & L1 & L0
    L2 --> L1 & L0
    L1 --> L0
```

---

## 📦 Complete 39-Repository Satellite Catalog

### Tier 0: Core Foundation (The Bedrock - Zero Dependencies)
| Repository | GitHub Remote | NuGet Package | Key Capabilities |
| :--- | :--- | :--- | :--- |
| **`ZeroPrimitives`** | [`kzxl/ZeroPrimitives`](https://github.com/kzxl/ZeroPrimitives) | `ZeroPrimitives.Core` | Pure C# zero-allocation primitive conversions, SSE4.2 CRC32C, unmanaged polymorphic struct pooling (`StructArenaPool`), span/pointer parsers, fast hex/base64, compiled object mapper. |
| **`ZeroConcurrency`** | [`kzxl/ZeroConcurrency`](https://github.com/kzxl/ZeroConcurrency) | `ZeroConcurrency` | Lock-free SPSC (`ZeroRingBuffer`) & MPMC (`ZeroMpmcRingBuffer`), CSP channels (`ZeroChannel`), pooled `ValueTask` sources (`ZeroPromise`), dedicated pinned threads (`ZeroDedicatedWorker`), ExecutionContext bypass. |
| **`ZeroSecurity`** | [`kzxl/ZeroSecurity`](https://github.com/kzxl/ZeroSecurity) | `ZeroSecurity` | Pure C# cryptographic suite: BLAKE3/FastSha256, HMAC, HKDF, PBKDF2, Cuckoo/Bloom Filter, X25519 ECDH, ChaCha20/Poly1305. |
| **`ZeroText`** | [`kzxl/ZeroText`](https://github.com/kzxl/ZeroText) | `ZeroText` | Pure C# zero-allocation text algorithms, fast regex, Knuth-Morris-Pratt (KMP) substring search, and Vietnamese diacritics removal normalizer. |

### Tier 1: Compute & System (Hardware & Numerics)
| Repository | GitHub Remote | NuGet Package | Key Capabilities |
| :--- | :--- | :--- | :--- |
| **`ZeroSystem`** | [`kzxl/ZeroSystem`](https://github.com/kzxl/ZeroSystem) | `ZeroSystem.Core` | Sovereign Windows native subsystem, hardware inventory telemetry (CPU, GPU, RAM, Storage, Network), and OS diagnostics. |
| **`ZeroCompression`** | [`kzxl/ZeroCompression`](https://github.com/kzxl/ZeroCompression) | `ZeroCompression.Core` | Streaming multi-codec compression (Zstandard, LZMA, Brotli, Gorilla float TSDB codec), sub-ms heuristic classifier, AES-256-GCM AEAD, TAR/ZIP containers. |
| **`ZeroTensor`** | [`kzxl/ZeroTensor`](https://github.com/kzxl/ZeroTensor) | `ZeroTensor.Core` | N-D strided memory layout, BFloat16 (`BFloat16`) instant bitshift conversions, INT4 packed quantization (`GemmInt4`), Level-3 BLAS (GEMM), mixed-precision arithmetic, SVD/QR/Cholesky matrix decompositions, Safetensors/Npy. |
| **`ZeroCompute`** | [`kzxl/ZeroCompute`](https://github.com/kzxl/ZeroCompute) | `ZeroCompute.Core` | 5-level CPU Parallel Compute Runtime (cache-aware tiling, SIMD Padé approximations, cross-platform physical core affinity), dual-socket NUMA awareness (`NumaTopology`), and Direct3D 11 GPU Compute Shaders. |
| **`ZeroAsset`** | [`kzxl/ZeroAsset`](https://github.com/kzxl/ZeroAsset) | `ZeroAsset` | Digital asset management (DAM), zero-byte variant branching (`#vc<n>`), hierarchical contiguous sorting, asset curation & cache keys. |

### Tier 2: Transport & Storage (Data & Comm Pipelines)
| Repository | GitHub Remote | NuGet Package | Key Capabilities |
| :--- | :--- | :--- | :--- |
| **`ZeroNetwork`** | [`kzxl/ZeroNetwork`](https://github.com/kzxl/ZeroNetwork) | `ZeroNetwork.Core` | High-performance network infrastructure, IP/CIDR math, IEEE OUI filtering, ARP table, WoL, parallel port scanner, embedded micro-HTTP server. |
| **`ZeroComm`** | [`kzxl/ZeroComm`](https://github.com/kzxl/ZeroComm) | `ZeroComm.Core` | Asynchronous low-latency TCP/Serial transport (`TCP_NODELAY`), circular DMA ring buffers, Modbus TCP/RTU master, Mitsubishi 3E Binary, Omron FINS. |
| **`ZeroBus`** | [`kzxl/ZeroBus`](https://github.com/kzxl/ZeroBus) | `ZeroBus.Core` | Real-Time Motion Fieldbus suite: CAN 2.0A/B & SocketCAN core, CANopen CiA 301 & CiA 402 Servo Drive Profile (PPM, PVM, CSP), EtherCAT Master (ESM, CoE mailbox, cyclic PDO exchange). |
| **`ZeroIoT`** | [`kzxl/ZeroIoT`](https://github.com/kzxl/ZeroIoT) | `ZeroIoT` | Industrial IoT edge connectors, MQTT 3.1.1/5.0 client with Exactly-Once QoS 2 (`PUBREC`/`PUBREL`/`PUBCOMP`) & in-flight tracking (`Qos2FlightTable`), OPC UA client with X.509 mTLS encryption, and TSDB streaming bridge. |
| **`ZeroRfid`** | [`kzxl/ZeroRfid`](https://github.com/kzxl/ZeroRfid) | `ZeroRfid.Core` | EPC Gen2 / ISO 18000-6C suite, UHF reader adapters, sliding-window anti-collision deduplication pipeline & simulator. |
| **`ZeroStorage`** | [`kzxl/ZeroStorage`](https://github.com/kzxl/ZeroStorage) | `ZeroStorage.Core` | Embedded TSDB, Facebook Gorilla Delta-of-Delta + XOR float compression (1.37 B/sample), MMF zero-copy persistence, IoT out-of-order ingestion, CRC32 WAL. |
| **`ZeroData`** | [`kzxl/ZeroData`](https://github.com/kzxl/ZeroData) | `ZeroData.Core`, `ZeroData.Sql` | Columnar DataFrame, SIMD relational hash joins, dynamic NL-to-SQL builder & schema metadata, compiled SQL expressions, pure C# Arrow IPC, Roslyn-less CodeGen. |
| **`ZeroVector`** | [`kzxl/ZeroVector`](https://github.com/kzxl/ZeroVector) | `ZeroVector.Core` | Embedded Vector Database & SIMD similarity metric engine, AVX2/FMA metrics (Cosine, DotProduct, Euclidean, Manhattan, Hamming), Flat contiguous index & HNSW graph index. |

### Tier 3: Perception & Intelligence (Signal, Vision, OCR, Audio, Motion & AI)
| Repository | GitHub Remote | NuGet Package | Key Capabilities |
| :--- | :--- | :--- | :--- |
| **`ZeroSignal`** | [`kzxl/ZeroSignal`](https://github.com/kzxl/ZeroSignal) | `ZeroSignal.Core` | In-place Cooley-Tukey FFT, real-time STFT spectrogram, zero-phase Butterworth `FiltFilt`, Extended Kalman Filter (EKF), VAD voice activity detector. |
| **`ZeroAudio`** | [`kzxl/ZeroAudio`](https://github.com/kzxl/ZeroAudio) | `ZeroAudio` | High-performance audio capture/playback, WAV/PCM codecs, channel mixing, circular DMA audio buffer, and sub-ms acoustic streaming. |
| **`ZeroGeometry`** | [`kzxl/ZeroGeometry`](https://github.com/kzxl/ZeroGeometry) | `ZeroGeometry.Core` | 3D ICP rigid cloud alignment, KdTree3D/RTree2D spatial queries, surface normal estimation, Sutherland-Hodgman clipping, 2D Delaunay triangulation, 2D Homography DLT & RANSAC. |
| **`ZeroMotion`** | [`kzxl/ZeroMotion`](https://github.com/kzxl/ZeroMotion) | `ZeroMotion.Core` | Industrial Robotics Kinematics & Motion Planning: Forward Kinematics (6-Axis, SCARA, Delta, Cartesian), Geometric Jacobians, CCD & Analytical Closed-Form Inverse Kinematics, 7-Phase Jerk-Limited S-Curve Trajectory, and ROS URDF model parser. |
| **`ZeroScan3D`** | [`kzxl/ZeroScan3D`](https://github.com/kzxl/ZeroScan3D) | `ZeroScan3D.Core` | Pure C# 3D spatial scanning & Visual SLAM, pinhole RGB-D camera unprojection, 6-DOF visual odometry tracking, incremental sparse voxel grid mapping, continuous TSDF volume integration, and Marching Cubes 3D surface mesh reconstruction (OBJ/PLY). |
| **`ZeroVideo`** | [`kzxl/ZeroVideo`](https://github.com/kzxl/ZeroVideo) | `ZeroVideo` | Industrial Motion JPEG client, RTSP 1.0 session transport, RFC 3550 RTP demuxing, H.264 NALU scanner & Exp-Golomb SPS parser, zero-LOH `VideoFramePool`, PTS playback. |
| **`ZeroAudioVisual`** | [`kzxl/ZeroAudioVisual`](https://github.com/kzxl/ZeroAudioVisual) | `ZeroAudioVisual` | Acoustic predictive maintenance, multi-channel microphone array beamforming & audio-visual defect localization. |
| **`ZeroInference`** | [`kzxl/ZeroInference`](https://github.com/kzxl/ZeroInference) | `ZeroInference.Core` | Polymorphic `IInferenceSession`, Pure C# ONNX binary model parser, Transformer operators (RoPE `RotaryEmbedding`, CPU cache-tiled `FlashAttentionKernel`), CPU execution graph & OnnxRuntime GPU providers, YOLOv8/v11 decoders. |
| **`ZeroNeural`** | [`kzxl/ZeroNeural`](https://github.com/kzxl/ZeroNeural) | `ZeroNeural.Core` | PyTorch-like reverse-mode automatic differentiation (Autograd) DAG tape, neural layers (`Linear`, `Sequential`, `Conv2D`, `Dropout`), AdamW/SGD. |
| **`ZeroOcr`** | [`kzxl/ZeroOcr`](https://github.com/kzxl/ZeroOcr) | `ZeroOcr.Core`, `ZeroOcr.Windows` | Pure C# zero-allocation OCR abstractions, AVX2 SIMD preprocessor (ITU-R BT.601, binarization), dot-matrix morphology, HPP projection deskewing, parallel multi-ROI inspection, and native Windows WinRT OCR engine. |
| **`ZeroTokenizer`** | [`kzxl/ZeroTokenizer`](https://github.com/kzxl/ZeroTokenizer) | `ZeroTokenizer.Core` | High-throughput Pure C# BPE & Tiktoken tokenizer (`cl100k_base`, `o200k_base`, LLaMA-3), UTF-8 byte-level fallback, and Priority-Knapsack Token Budgeter. |
| **`ZeroLlm`** | [`kzxl/ZeroLlm`](https://github.com/kzxl/ZeroLlm) | `ZeroLlm.Core` | Pure C# Small Language Model runtime, GGUF v2/v3 binary parser, Paged KV-Cache allocator, Transformer decoder (RMSNorm, RoPE, SwiGLU, GQA), and token sampling engine. |

### Tier 4: Graphics & Spatial 3D (GPU Rendering)
| Repository | GitHub Remote | NuGet Package | Key Capabilities |
| :--- | :--- | :--- | :--- |
| **`ZeroGraphics`** | [`kzxl/ZeroGraphics`](https://github.com/kzxl/ZeroGraphics) | `ZeroGraphics.Core` | Render Hardware Interface (RHI - Null, D3D11, and cross-platform Vulkan 1.0+ `VulkanRhiDevice`), COM VTable D3D11/D2D, pure C# Graphics Interception (`ComVTableHook`), Standardized Color Spaces & Bradford adaptation, Zero-LOH NCC & blur, 144Hz waveforms, Barcode HRI suite. |
| **`ZeroCharts`** | [`kzxl/ZeroCharts`](https://github.com/kzxl/ZeroCharts) | `ZeroCharts` | Direct2D GPU high-density telemetry strip charts, dynamic multi-axis graphs, and real-time streaming data visualizers. |
| **`ZeroTwin3D`** | [`kzxl/ZeroTwin3D`](https://github.com/kzxl/ZeroTwin3D) | `ZeroTwin3D` | Pure C# 3D digital twin spatial scene graph, Wavefront OBJ & glTF 2.0 / GLB 3D model loaders, Direct3D 11 rendering pipeline, orbit/fly camera navigation. |
| **`Zero3D`** | [`kzxl/Zero3D`](https://github.com/kzxl/Zero3D) | `Zero3D` | General-purpose 3D mathematics, camera matrices, lighting models, and geometry mesh rendering. |

### Tier 5: Presentation & Orchestration (User Layer & Reporting)
| Repository | GitHub Remote | NuGet Package | Key Capabilities |
| :--- | :--- | :--- | :--- |
| **`ZeroDocuments`** | [`kzxl/ZeroDocuments`](https://github.com/kzxl/ZeroDocuments) | `ZeroDocuments.Core` | Pure C# zero-dependency OpenXML Excel (.xlsx) reader/writer and RFC 4180 CSV tokenizer/parser. |
| **`ZeroReports`** | [`kzxl/ZeroReports`](https://github.com/kzxl/ZeroReports) | `ZeroReports` | Pure C# high-speed PDF & industrial thermal barcode label rendering without GDI+ (ZPL/TSPL/ESC-POS emulation). |
| **`ZeroPipeline`** | [`kzxl/ZeroPipeline`](https://github.com/kzxl/ZeroPipeline) | `ZeroPipeline.Core` | Directed acyclic graph (DAG) scheduler (Kahn sort), industrial inspection & vision nodes (Color Space, Homography 2D, Caliper, Barcode, OCR Inspection, AI), declarative JSON recipes, and visual node canvas. |
| **`ZeroUI`** | [`kzxl/ZeroUI`](https://github.com/kzxl/ZeroUI) | `ZeroUI.Core` | ISA-101 Industrial HMI Design System Handbook (`STD-HMI-001`), `ZAiChatBox` AI copilot streaming chat (WPF & WinForms), `ZOcrViewer` & `ZDocumentDeskew` inspection, Obsidian Dark ergonomics (`#11131F`), 48px+ touch targets, 10M+ rows virtual grid, single-HWND D3DCanvas, 40+ industrial SCADA controls, Media & Creative Editors Suite. |
| **`ZeroUI.React`** | [`kzxl/ZeroUI.React`](https://github.com/kzxl/ZeroUI.React) | `@zeroui/react` | Enterprise & Industrial React component suite for SCADA, connected button clusters, universal theme token synchronization with Desktop. |
| **`ZeroAgent`** | [`kzxl/ZeroAgent`](https://github.com/kzxl/ZeroAgent) | `ZeroAgent.Core` | Pure C# Cognitive ReAct execution loop (Thought-Action-Observation), Zero-reflection tool calling registry, episodic memory recall backed by ZeroVector, DynamicDatabaseQueryTool NL-to-SQL engine, and CSP multi-agent swarm. |
| **`ZeroPrompt`** | [`kzxl/ZeroPrompt`](https://github.com/kzxl/ZeroPrompt) | `ZeroPrompt.Core` | Pure C# prompt templating, Pushdown Automaton (PDA) JSON Grammar state machine, grammar-constrained logit masking, and dynamic few-shot exemplar selector. |

---

## 🚀 Cross-Library Synergy & Architectural Combinations (Tiềm năng kết hợp)

The defining advantage of the ZeroPlatform is its **compound architectural synergy**. Subsystems seamlessly connect along the strict 6-tier DAG to form end-to-end, ultra-high-performance industrial solutions without bringing in external runtime dependencies:

### 1. Autonomous Industrial Copilot & Natural Language Data Analytics
* **`ZeroUI` (`ZAiChatBox`)** ➔ Embedded native streaming AI assistant control for WinForms and WPF.
* **`ZeroAgent`** ➔ Deterministic ReAct loop executing tools and planning queries.
* **`ZeroPrompt`** ➔ PDA JSON Grammar engine constraining token generation to valid database queries and schemas.
* **`ZeroLlm` & `ZeroTokenizer`** ➔ Pure C# local GGUF SLM inference with Paged KV-Cache on CPU/GPU.
* **`ZeroData`** ➔ Dynamic NL-to-SQL builder & schema introspection running SIMD queries over million-row DataFrames.
* **`ZeroVector`** ➔ Semantic episodic memory and database schema catalog retrieval via AVX2 HNSW index.

### 2. Edge Vision Inspection, OCR & Compliance Audit Suite
* **`ZeroVideo`** ➔ Ingests RTSP/MJPEG industrial camera feeds with zero-LOH frame pooling.
* **`ZeroGraphics` & `ZeroOcr`** ➔ AVX2 SIMD preprocessor, HPP deskewing, and sub-pixel bounding box OCR extraction.
* **`ZeroUI` (`ZOcrViewer`)** ➔ Operator visualization with confidence overlays, text search, and deskew calipers.
* **`ZeroAgent`** ➔ Automated triage comparing scanned lot/serial codes against production recipes.
* **`ZeroReports` & `ZeroDocuments`** ➔ Generates 21 CFR Part 11 compliant audit trail PDFs and OpenXML Excel reports.

### 3. SCADA Telemetry Stream Ingestion, Predictive Maintenance & High-Frequency Visualization
* **`ZeroIoT` & `ZeroComm`** ➔ High-speed fieldbus/MQTT ingestion at >100,000 sensor samples/sec.
* **`ZeroStorage`** ➔ Facebook Gorilla Delta-of-Delta + XOR compression (1.37 B/sample) in memory-mapped WAL files.
* **`ZeroData` & `ZeroSignal`** ➔ Columnar sliding windows + FFT/STFT spectral vibration analysis.
* **`ZeroTensor` & `ZeroCompute`** ➔ Quantized INT4/BFloat16 neural inference predicting bearing fatigue.
* **`ZeroCharts` & `ZeroUI`** ➔ Real-time 144Hz telemetry waveforms and ISA-101 alarm summaries at 60 FPS.

### 4. 3D Spatial Digital Twin & Multi-Channel Acoustic Defect Mapping
* **`ZeroTwin3D` & `Zero3D`** ➔ Direct3D 11 spatial CAD rendering (glTF 2.0 / OBJ) with orbit/fly navigation.
* **`ZeroAudioVisual`** ➔ Delay-and-sum acoustic beamforming localizing ultrasound gas leaks or bearing whine.
* **`ZeroGeometry`** ➔ 3D ICP point-cloud alignment projecting acoustic heatmaps onto equipment CAD meshes.
* **`ZeroIoT` & `ZeroUI`** ➔ Live machine telemetry tags pinned to 3D equipment coordinates.

### 5. High-Throughput Offline Hybrid RAG & Knowledge Synthesis
* **`ZeroText`** ➔ Zero-alloc Vietnamese text normalization (diacritics removal, accent-insensitive search) and KMP search.
* **`ZeroTokenizer`** ➔ Tiktoken BPE tokenization with Knapsack context token budgeter.
* **`ZeroVector`** ➔ AVX2 SIMD similarity engine searching HNSW graph collections.
* **`ZeroData`** ➔ Fused `SelectionMask` bitwise filters restricting vector candidates by metadata.
* **`ZeroPrompt` & `ZeroAgent`** ➔ Synthesizes step-by-step repair guides delivered directly to operators via `ZAiChatBox`.

---

## 🚀 Cloning and Developing the Full Suite

`ZeroPrimitives` and `ZeroUI` are independent git submodules; all other C# subsystems are tracked directly inside `ZeroPlatform`:

```powershell
# Clone ZeroPlatform together with active submodules (ZeroPrimitives, ZeroUI)
git clone --recursive https://github.com/kzxl/ZeroPlatform.git
cd ZeroPlatform

# For an existing clone:
git submodule update --init --recursive
```

Once cloned, open `ZeroPlatform.slnx` in Visual Studio 2022+ or Rider to build, test, and run the complete suite organized neatly by architectural tier.

---

## 🔄 CI/CD Packaging & NuGet Publication

`.github/workflows/publish-packages.yml` runs independently across three repositories:
- **`kzxl/ZeroPlatform`** (`v*` tag): builds, tests, packs, and publishes Tier 0B–5 platform packages (excluding `ZeroPrimitives.Core` and `ZeroUI.*`).
- **`kzxl/ZeroPrimitives`** (`v*` tag): publishes `ZeroPrimitives.Core` with Tier-0A zero-dependency checks.
- **`kzxl/ZeroUI`** (`v*` tag): publishes the 21-package `ZeroUI.*` family with whole-family lockstep and upstream NuGet verification.

All three workflows publish to **NuGet.org** via OIDC Trusted Publishing (`NuGet/login@v1`, fallback `NUGET_API_KEY`).

---

## 📄 Authors & License

Architected and developed by **Phong Võ** (`kzxl`). Released under the **MIT License**.
