# JAPZ Channel Playout Pro V4 — Windows development build

V3 is preserved in the `v3-preserved` branch and remains unchanged on main. V4 is developed on `v4-development`. The Windows installer is built by GitHub Actions; see the V4 Windows installer workflow artifacts.

## Operation

1. Import videos or folders into the media library (or drop files onto it). Search the library, select a clip and add it to the channel playlist.
2. Preview a clip with play, pause, seek, volume and full-screen controls. Escape closes a full-screen window.
3. Set a unique output destination per channel. Supported FFmpeg outputs: UDP, SRT, RTMP, HLS file path and `hdmi://local` (FFplay full-screen local desktop output; move its window to an HDMI-connected extended display as needed).
4. Save channel settings and start the channel. Additional channel profiles can start independently. Program independently decodes a local MPEG-TS branch of the actual encoded stream, not a remote receiver confidence feed.
5. Configure logo geometry/opacity, ticker text/size/speed/font/colour/direction and L-shape dimensions in Graphics. Save settings to restart the current programme at its estimated position. This is not a seamless mixer.
6. Create events with HH:MM, daily/weekly day or a specific date, duration (0 = natural length) and repeat count. Full-screen ads and montages interrupt the programme and return to its saved position; graphic events apply overlays for the specified duration.
7. Choose a backup video and use Emergency when needed. Encoder errors attempt the backup once; further errors stop the affected channel. Activity and encoder logs are stored in the local V4 application data directory.
8. Configuration backup/restore uses JSON. Stop channels before restoring. The first V4 launch imports the V3 channel configuration if no V4 configuration exists.

## Verification and limitations

- The Windows workflow publishes a self-contained .NET 8 WPF app, bundles FFmpeg/FFprobe/FFplay, tests a synthetic compositing/audio pipeline and a local MPEG-TS encoded confidence feed, builds a separate V4 Inno Setup installer, generates a SHA-256 checksum and smoke-tests offline installation/startup.
- Real media, network receivers and physical HDMI devices require on-site testing. The Program image is sampled from a separately decoded local encoded stream at up to four UI refreshes per second; remote receiver confidence and full-motion HDMI playback require testing.
- Output restarts at clips, interruptions and live graphic changes; continuity or frame-accurate transitions are not guaranteed. HLS/RTMP/SRT interoperability and long-run timing need testing.
- Audio meters represent encoder-side RMS levels; mono sources may have only a left reading. Actual device levels require testing.
- Playlist start/end values are estimates at the time the list is refreshed, rather than an independent clock-locked broadcast automation schedule.
- Schedule entries are evaluated during their scheduled minute while a channel is running. Simultaneously due entries, repeats, missing media, recovery and long-running multi-channel performance need operator acceptance testing.
- V4 should not be relied on for unattended production broadcasting until validated on the target hardware and receiver.
