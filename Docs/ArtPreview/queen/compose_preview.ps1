Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies 'System.Drawing.dll', 'System.dll' -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public static class TailPreviewComposer {
    public static Bitmap FadeTailOut(Bitmap source, int startY, int endY) {
        var result = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
        var rect = new Rectangle(0, 0, source.Width, source.Height);
        var src = source.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var dst = result.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        var row = new byte[source.Width * 4];
        for (int y = 0; y < source.Height; y++) {
            Marshal.Copy(IntPtr.Add(src.Scan0, y * src.Stride), row, 0, row.Length);
            for (int x = 0; x < source.Width; x++) {
                double opacity = y <= startY ? 1.0 : (y >= endY ? 0.0 : (double)(endY - y) / (endY - startY));
                if ((x >= 610 && y > 320) || (x > 430 && y > 420)) opacity = 0.0;
                if (opacity < 1.0)
                    row[x * 4 + 3] = (byte)(row[x * 4 + 3] * opacity);
            }
            Marshal.Copy(row, 0, IntPtr.Add(dst.Scan0, y * dst.Stride), row.Length);
        }
        source.UnlockBits(src);
        result.UnlockBits(dst);
        return result;
    }

}
'@

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$source = [System.Drawing.Bitmap]::FromFile((Join-Path $root 'src\queen_p1.png'))
$tail = [System.Drawing.Bitmap]::FromFile((Join-Path $root 'queen_phase1_tail_layer.png'))
$upper = [TailPreviewComposer]::FadeTailOut($source, 415, 455)
$output = [System.Drawing.Bitmap]::new(834, 960, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [System.Drawing.Graphics]::FromImage($output)
$graphics.Clear([System.Drawing.Color]::FromArgb(6, 38, 54))
$graphics.DrawImage($upper, 0, 0)
$graphics.DrawImage($tail, 0, 0)
$outerRod = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(255, 18, 26, 42), 15)
$metalRod = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(255, 96, 71, 59), 9)
$rodGlint = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(220, 223, 187, 137), 2)
$graphics.DrawLine($outerRod, 151, 386, 270, 665)
$graphics.DrawLine($metalRod, 151, 386, 270, 665)
$graphics.DrawLine($rodGlint, 148, 389, 267, 668)
$outerRod.Dispose(); $metalRod.Dispose(); $rodGlint.Dispose()
$graphics.Dispose()
$output.Save((Join-Path $root 'queen_phase1_combined.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$output.Dispose()
$upper.Dispose()
$tail.Dispose()
$source.Dispose()
