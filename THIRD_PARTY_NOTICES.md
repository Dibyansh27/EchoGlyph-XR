# Third-party components and attribution

The team's contribution is the application, native audio pipeline integration, alert policy, privacy controls, Guardian/AR presentation, prototype personalization and evaluation infrastructure. **The team did not invent or train the bundled YAMNet foundation model.**

- YAMNet: Google/TensorFlow audio-event model, predicting 521 AudioSet categories. [Model documentation](https://www.tensorflow.org/hub/tutorials/yamnet), [source and model description](https://github.com/tensorflow/models/tree/master/research/audioset/yamnet). Bundled model: `https://storage.googleapis.com/mediapipe-models/audio_classifier/yamnet/float32/1/yamnet.tflite`. The class map comes from the TensorFlow models repository. TensorFlow models code/class-map distribution uses Apache-2.0; review the model's accompanying license/model card before redistribution beyond the capstone.
- LiteRT Android Interpreter runtime/API **1.4.2**: Google AI Edge, Apache-2.0, retrieved from Google's Maven repository. [Official Android runtime documentation](https://developers.google.com/edge/litert/android). Interpreter compatibility is used rather than a cloud service.
- Unity **6000.2.2f1**, uGUI, AR Foundation **6.2.1**, ARCore XR Plugin **6.2.1**, XR Management **4.5.2**, and transitive Unity packages: their respective Unity licenses and terms apply. Exact resolved versions appear in `unity-app/Packages/packages-lock.json`. Unity is separately installed and not part of the team's original source.
- Google ARCore / Google Play Services for AR: Google's respective license/terms and device support requirements apply. [AR Foundation install documentation](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.2/manual/project-setup/install-arfoundation.html).
- Python research tooling uses TensorFlow 2.15.1 (Apache-2.0), NumPy 1.26.4 (BSD-3-Clause) and their transitive dependencies. [TensorFlow keyword tutorial](https://www.tensorflow.org/tutorials/audio/simple_audio) explains the research task; the provided raw-waveform baseline is a separate starting implementation.

The procedural Guardian and app layout are constructed in source; there are no externally downloaded character meshes, texture packs, licensed stock photographs or voice recordings.

## Reproducibility and redistribution

`scripts/Fetch-Dependencies.ps1` pins SHA-256 digests and checks downloaded runtime/model assets. Do not silently accept a changed download. Preserve upstream license notices in included AARs, Unity package distributions and exported releases. APK signing, store distribution requirements and model-license review remain release responsibilities; this repository is a local academic prototype.
