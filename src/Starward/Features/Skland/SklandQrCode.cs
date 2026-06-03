using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;

namespace Starward.Features.Skland;

internal static class SklandQrCode
{
    private const int Version = 5;

    private const int Size = Version * 4 + 17;

    private const int DataCodewords = 108;

    private const int EccCodewords = 26;


    public static WriteableBitmap CreateBitmap(string text, int scale = 6, int border = 4)
    {
        bool[,] modules = Encode(text);
        int pixels = (Size + border * 2) * scale;
        var bitmap = new WriteableBitmap(pixels, pixels);
        using var stream = bitmap.PixelBuffer.AsStream();
        byte[] buffer = new byte[pixels * pixels * 4];
        Array.Fill<byte>(buffer, 0xFF);
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                if (!modules[x, y])
                {
                    continue;
                }
                int px0 = (x + border) * scale;
                int py0 = (y + border) * scale;
                for (int dy = 0; dy < scale; dy++)
                {
                    int row = (py0 + dy) * pixels;
                    for (int dx = 0; dx < scale; dx++)
                    {
                        int index = (row + px0 + dx) * 4;
                        buffer[index + 0] = 0;
                        buffer[index + 1] = 0;
                        buffer[index + 2] = 0;
                        buffer[index + 3] = 0xFF;
                    }
                }
            }
        }
        stream.Write(buffer, 0, buffer.Length);
        bitmap.Invalidate();
        return bitmap;
    }


    private static bool[,] Encode(string text)
    {
        byte[] data = Encoding.UTF8.GetBytes(text);
        if (data.Length > 100)
        {
            throw new ArgumentException("Skland scan URL is too long for the local QR encoder.", nameof(text));
        }

        var bits = new List<int>();
        AppendBits(bits, 0b0100, 4);
        AppendBits(bits, data.Length, 8);
        foreach (byte b in data)
        {
            AppendBits(bits, b, 8);
        }
        int capacityBits = DataCodewords * 8;
        int terminator = Math.Min(4, capacityBits - bits.Count);
        AppendBits(bits, 0, terminator);
        while (bits.Count % 8 != 0)
        {
            bits.Add(0);
        }
        var codewords = new List<byte>();
        for (int i = 0; i < bits.Count; i += 8)
        {
            int value = 0;
            for (int j = 0; j < 8; j++)
            {
                value = (value << 1) | bits[i + j];
            }
            codewords.Add((byte)value);
        }
        for (int pad = 0; codewords.Count < DataCodewords; pad++)
        {
            codewords.Add((byte)(pad % 2 == 0 ? 0xEC : 0x11));
        }

        byte[] ecc = ReedSolomonComputeRemainder(codewords.ToArray(), ReedSolomonComputeDivisor(EccCodewords));
        byte[] allCodewords = new byte[DataCodewords + EccCodewords];
        codewords.CopyTo(allCodewords, 0);
        ecc.CopyTo(allCodewords, DataCodewords);

        bool[,] modules = new bool[Size, Size];
        bool[,] isFunction = new bool[Size, Size];
        DrawFunctionPatterns(modules, isFunction);
        DrawCodewords(modules, isFunction, allCodewords);
        ApplyMask0(modules, isFunction);
        DrawFormatBits(modules, isFunction);
        return modules;
    }


    private static void AppendBits(List<int> bits, int value, int length)
    {
        for (int i = length - 1; i >= 0; i--)
        {
            bits.Add((value >>> i) & 1);
        }
    }


    private static void DrawFunctionPatterns(bool[,] modules, bool[,] isFunction)
    {
        DrawFinderPattern(modules, isFunction, 3, 3);
        DrawFinderPattern(modules, isFunction, Size - 4, 3);
        DrawFinderPattern(modules, isFunction, 3, Size - 4);
        DrawAlignmentPattern(modules, isFunction, 30, 30);
        for (int i = 0; i < Size; i++)
        {
            bool color = i % 2 == 0;
            if (!isFunction[6, i])
            {
                SetFunctionModule(modules, isFunction, 6, i, color);
            }
            if (!isFunction[i, 6])
            {
                SetFunctionModule(modules, isFunction, i, 6, color);
            }
        }
        SetFunctionModule(modules, isFunction, 8, Size - 8, true);
        for (int i = 0; i < 9; i++)
        {
            if (i != 6)
            {
                SetFunctionModule(modules, isFunction, 8, i, false);
                SetFunctionModule(modules, isFunction, i, 8, false);
            }
        }
        for (int i = 0; i < 8; i++)
        {
            SetFunctionModule(modules, isFunction, Size - 1 - i, 8, false);
            SetFunctionModule(modules, isFunction, 8, Size - 1 - i, false);
        }
    }


    private static void DrawFinderPattern(bool[,] modules, bool[,] isFunction, int centerX, int centerY)
    {
        for (int dy = -4; dy <= 4; dy++)
        {
            for (int dx = -4; dx <= 4; dx++)
            {
                int x = centerX + dx;
                int y = centerY + dy;
                if (x < 0 || y < 0 || x >= Size || y >= Size)
                {
                    continue;
                }
                int dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
                SetFunctionModule(modules, isFunction, x, y, dist != 2 && dist != 4);
            }
        }
    }


    private static void DrawAlignmentPattern(bool[,] modules, bool[,] isFunction, int centerX, int centerY)
    {
        for (int dy = -2; dy <= 2; dy++)
        {
            for (int dx = -2; dx <= 2; dx++)
            {
                int dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
                SetFunctionModule(modules, isFunction, centerX + dx, centerY + dy, dist != 1);
            }
        }
    }


    private static void SetFunctionModule(bool[,] modules, bool[,] isFunction, int x, int y, bool value)
    {
        modules[x, y] = value;
        isFunction[x, y] = true;
    }


    private static void DrawCodewords(bool[,] modules, bool[,] isFunction, byte[] data)
    {
        int bitIndex = 0;
        int direction = -1;
        int x = Size - 1;
        int y = Size - 1;
        while (x > 0)
        {
            if (x == 6)
            {
                x--;
            }
            for (int i = 0; i < Size; i++)
            {
                for (int dx = 0; dx < 2; dx++)
                {
                    int xx = x - dx;
                    if (!isFunction[xx, y] && bitIndex < data.Length * 8)
                    {
                        modules[xx, y] = ((data[bitIndex >>> 3] >>> (7 - (bitIndex & 7))) & 1) != 0;
                        bitIndex++;
                    }
                }
                y += direction;
                if (y < 0 || y >= Size)
                {
                    y -= direction;
                    direction = -direction;
                    break;
                }
            }
            x -= 2;
        }
    }


    private static void ApplyMask0(bool[,] modules, bool[,] isFunction)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                if (!isFunction[x, y] && ((x + y) & 1) == 0)
                {
                    modules[x, y] = !modules[x, y];
                }
            }
        }
    }


    private static void DrawFormatBits(bool[,] modules, bool[,] isFunction)
    {
        int bits = GetFormatBits();
        for (int i = 0; i <= 5; i++)
        {
            SetFunctionModule(modules, isFunction, 8, i, GetBit(bits, i));
        }
        SetFunctionModule(modules, isFunction, 8, 7, GetBit(bits, 6));
        SetFunctionModule(modules, isFunction, 8, 8, GetBit(bits, 7));
        SetFunctionModule(modules, isFunction, 7, 8, GetBit(bits, 8));
        for (int i = 9; i < 15; i++)
        {
            SetFunctionModule(modules, isFunction, 14 - i, 8, GetBit(bits, i));
        }
        for (int i = 0; i < 8; i++)
        {
            SetFunctionModule(modules, isFunction, Size - 1 - i, 8, GetBit(bits, i));
        }
        for (int i = 8; i < 15; i++)
        {
            SetFunctionModule(modules, isFunction, 8, Size - 15 + i, GetBit(bits, i));
        }
        SetFunctionModule(modules, isFunction, 8, Size - 8, true);
    }


    private static bool GetBit(int value, int index)
    {
        return ((value >>> index) & 1) != 0;
    }


    private static int GetFormatBits()
    {
        int data = (1 << 3) | 0; // ECC low, mask 0.
        int rem = data;
        for (int i = 0; i < 10; i++)
        {
            rem = (rem << 1) ^ (((rem >>> 9) & 1) * 0x537);
        }
        return ((data << 10) | rem) ^ 0x5412;
    }


    private static byte[] ReedSolomonComputeDivisor(int degree)
    {
        byte[] result = new byte[degree];
        result[degree - 1] = 1;
        int root = 1;
        for (int i = 0; i < degree; i++)
        {
            for (int j = 0; j < result.Length; j++)
            {
                result[j] = ReedSolomonMultiply(result[j], (byte)root);
                if (j + 1 < result.Length)
                {
                    result[j] ^= result[j + 1];
                }
            }
            root = ReedSolomonMultiply((byte)root, 0x02);
        }
        return result;
    }


    private static byte[] ReedSolomonComputeRemainder(byte[] data, byte[] divisor)
    {
        byte[] result = new byte[divisor.Length];
        foreach (byte b in data)
        {
            byte factor = (byte)(b ^ result[0]);
            Array.Copy(result, 1, result, 0, result.Length - 1);
            result[^1] = 0;
            for (int i = 0; i < result.Length; i++)
            {
                result[i] ^= ReedSolomonMultiply(divisor[i], factor);
            }
        }
        return result;
    }


    private static byte ReedSolomonMultiply(byte x, byte y)
    {
        int z = 0;
        for (int i = 7; i >= 0; i--)
        {
            z = (z << 1) ^ ((z >>> 7) * 0x11D);
            z ^= ((y >>> i) & 1) * x;
        }
        return (byte)z;
    }
}
