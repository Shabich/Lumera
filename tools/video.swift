// Assemble des dossiers d'images (un par scène) en une vidéo MP4 qui boucle, avec des fondus.
// Usage : swift tools/video.swift sortie.mp4 scene1 scene2 ...
import AVFoundation
import ImageIO

let args = Array(CommandLine.arguments.dropFirst())
guard args.count >= 3 else { fatalError("usage : sortie.mp4 scene1 scene2 …") }
let (width, height, fps, fade) = (1920, 1080, Int32(30), 18)
let scenes: [[URL]] = args.dropFirst().map { folder in
    try! FileManager.default.contentsOfDirectory(at: URL(fileURLWithPath: folder), includingPropertiesForKeys: nil)
        .filter { $0.pathExtension == "jpg" }.sorted { $0.lastPathComponent < $1.lastPathComponent }
}
func image(_ url: URL) -> CGImage { CGImageSourceCreateImageAtIndex(CGImageSourceCreateWithURL(url as CFURL, nil)!, 0, nil)! }

let output = URL(fileURLWithPath: args[0])
try? FileManager.default.removeItem(at: output)
let writer = try! AVAssetWriter(outputURL: output, fileType: .mp4)
writer.shouldOptimizeForNetworkUse = true
let input = AVAssetWriterInput(mediaType: .video, outputSettings: [
    AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: width, AVVideoHeightKey: height,
    AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: 9_000_000,
                                      AVVideoProfileLevelKey: AVVideoProfileLevelH264HighAutoLevel]])
input.expectsMediaDataInRealTime = false
let adaptor = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: input, sourcePixelBufferAttributes: [
    kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32ARGB,
    kCVPixelBufferWidthKey as String: width, kCVPixelBufferHeightKey as String: height])
writer.add(input)
writer.startWriting()
writer.startSession(atSourceTime: .zero)

var frame: Int64 = 0
func write(_ under: URL, _ over: URL?, _ alpha: CGFloat) {
    autoreleasepool {
        while !input.isReadyForMoreMediaData { usleep(2000) }
        var buffer: CVPixelBuffer?
        CVPixelBufferPoolCreatePixelBuffer(nil, adaptor.pixelBufferPool!, &buffer)
        CVPixelBufferLockBaseAddress(buffer!, [])
        let context = CGContext(data: CVPixelBufferGetBaseAddress(buffer!), width: width, height: height, bitsPerComponent: 8,
            bytesPerRow: CVPixelBufferGetBytesPerRow(buffer!), space: CGColorSpaceCreateDeviceRGB(),
            bitmapInfo: CGImageAlphaInfo.noneSkipFirst.rawValue)!
        let full = CGRect(x: 0, y: 0, width: width, height: height)
        context.draw(image(under), in: full)
        if let over { context.setAlpha(alpha); context.draw(image(over), in: full) }
        CVPixelBufferUnlockBaseAddress(buffer!, [])
        adaptor.append(buffer!, withPresentationTime: CMTime(value: frame, timescale: fps))
        frame += 1
    }
}
// Chaque scène se fond dans la suivante, et la dernière dans la première : la boucle ne saute pas.
for (i, scene) in scenes.enumerated() {
    let next = scenes[(i + 1) % scenes.count]
    for k in fade..<(scene.count - fade) { write(scene[k], nil, 0) }
    for k in 0..<fade { write(scene[scene.count - fade + k], next[k], CGFloat(k + 1) / CGFloat(fade + 1)) }
}
input.markAsFinished()
let done = DispatchSemaphore(value: 0)
writer.finishWriting { done.signal() }
done.wait()
print("\(output.lastPathComponent) : \(frame) images, \(writer.status == .completed ? "ok" : String(describing: writer.error))")
