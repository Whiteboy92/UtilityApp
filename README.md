# Utility App

A WPF desktop application that provides various media and file management utilities for Windows.

## Features

### 🎵 YouTube Playlist Downloader
Download multiple songs from YouTube playlists with automatic file fixing and tagging.
- Download a specified number of songs from a playlist
- Automatic filename cleanup and ID3 tag fixing
- Progress tracking with real-time updates
- Remembers the last downloaded song position

### 🎬 Video Compressor
Compress MP4 videos to reduce file size while maintaining quality.
- Select individual MP4 files for compression
- Real-time compression progress
- Maintains video quality while reducing file size
- Detailed completion report with time statistics

### 🖼️ HEIC to PNG Converter
Convert Apple HEIC image files to PNG format for wider compatibility.
- Batch convert all HEIC files in a folder
- Preserves image quality during conversion
- Progress tracking for multiple files
- Detailed conversion report

### 📁 File Manager
Move and organize MP3 files with automatic tagging.
- Move MP3 files from source to destination folder
- Automatic track numbering based on artist name
- Album tagging for organized music libraries
- Handles duplicate filenames intelligently

## Technology Stack

- **.NET 8.0** - Modern .NET framework
- **WPF** - Windows Presentation Foundation for UI
- **yt-dlp** - YouTube video downloading
- **Magick.NET** - Image processing (HEIC conversion)
- **TagLibSharp** - MP3 metadata/tag editing

## Requirements

- Windows 10 or later
- .NET 8.0 Runtime

## Installation

1. Download the latest release from the releases page
2. Extract the files to a folder
3. Run `UtilityApp.exe`

## Usage

### YouTube Downloader
1. Click "Download YouTube Playlist"
2. Enter the number of songs you want to download
3. Wait for download and automatic file fixing to complete
4. Files are saved to `C:\Whiteboy\Playlist`

### Video Compressor
1. Click "Compress MP4 Video"
2. Select an MP4 file from the file dialog
3. Wait for compression to complete
4. Compressed file is saved in the same location

### HEIC Converter
1. Click "Convert Heic to PNG"
2. Select a folder containing HEIC files
3. Wait for conversion to complete
4. PNG files are created in the same folder

### Move Fixed Files
1. Click "Move Fixed Files"
2. Files are moved from `C:\Whiteboy\Playlist` to `C:\Whiteboy\Admin\Music Mp3`
3. Files are automatically tagged with track numbers and album name

## Features in Detail

### User-Friendly Interface
- Modern, clean UI with custom title bar
- Real-time progress indicators for all operations
- Detailed success/error messages
- Cancel operations at any time

### Smart File Handling
- Automatic filename sanitization
- Duplicate file detection and handling
- Error recovery and reporting
- Progress persistence across sessions

### Batch Processing
- Process multiple files simultaneously
- Detailed statistics and timing information
- Error logging for failed operations

## Building from Source

1. Clone the repository
```bash
git clone https://github.com/yourusername/UtilityApp.git
```

2. Open `UtilityApp.sln` in Visual Studio 2022 or later

3. Restore NuGet packages
```bash
dotnet restore
```

4. Build the solution
```bash
dotnet build
```

5. Run the application
```bash
dotnet run
```

## Dependencies

- **Magick.NET-Q8-x64** - Image processing library
- **TagLibSharp** - Audio metadata editing
- **yt-dlp.exe** - YouTube downloading tool (included in Tools folder)

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## License

This project is provided as-is for personal use.

## Notes

- Some features use hardcoded paths that may need adjustment for your system
- YouTube downloading requires an active internet connection
- Video compression time depends on file size and system performance
- HEIC conversion requires Windows 10 or later with codec support

## Troubleshooting

**YouTube downloads fail:**
- Ensure yt-dlp.exe is in the Tools folder
- Check your internet connection
- Verify the playlist is publicly accessible

**HEIC conversion not working:**
- Ensure you have HEIC codec support installed on Windows
- Check that the folder contains valid HEIC files

**Video compression is slow:**
- Compression time depends on video file size and complexity
- Ensure sufficient disk space is available
- Close other resource-intensive applications

## Support

For issues, questions, or suggestions, please open an issue on GitHub.

