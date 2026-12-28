# MP3 reference signal

`sweep.mp3` is a synthetic mono sweep from 310 Hz to 790 Hz over 600 ms. It contains no recording, speech or game audio. The project includes the encoded file so running the regression suite does not require FFmpeg.

[The detector regression](../RadarRegressionTests.cs) loads the MP3 through the application's decoder, compares it with its own decoded signal and then presents a separate 2 kHz tone. Keeping the fixture in MP3 format preserves coverage of the compressed audio path.

To make a new copy in an empty directory with FFmpeg and libmp3lame, use

```sh
ffmpeg -f lavfi -i "aevalsrc=0.25*sin(2*PI*(310*t+400*t*t)):s=48000:d=0.6" -af "afade=t=in:d=0.01,afade=t=out:st=0.57:d=0.03" -ac 1 -c:a libmp3lame -b:a 96k -map_metadata -1 -write_xing 1 -n sweep.mp3
```

Different encoder versions can produce different bytes for the same signal.
