using System.Collections;
using System.Security.Cryptography;
using System.Text;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 基于内存位图的布隆过滤器实现。
/// </summary>
public sealed class InMemoryBloomFilter
{
    /// <summary>
    /// 位图存储。
    /// </summary>
    private readonly BitArray _bits;

    /// <summary>
    /// 位图长度。
    /// </summary>
    private readonly int _size;

    /// <summary>
    /// 哈希函数数量。
    /// </summary>
    private readonly int _hashCount;

    /// <summary>
    /// 并发访问锁。
    /// </summary>
    private readonly Lock _syncLock = new();

    /// <summary>
    /// 初始化布隆过滤器实例。
    /// </summary>
    /// <param name="size">位图长度。</param>
    /// <param name="hashCount">哈希函数数量。</param>
    public InMemoryBloomFilter(int size, int hashCount)
    {
        if (size <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "布隆过滤器位数组长度必须大于零。");
        }

        if (hashCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hashCount), "布隆过滤器哈希函数数量必须大于零。");
        }

        _size = size;
        _hashCount = hashCount;
        _bits = new BitArray(_size);
    }

    /// <summary>
    /// 向布隆过滤器写入一个值。
    /// </summary>
    /// <param name="value">待写入值。</param>
    public void Add(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        int[] indexes = GetIndexes(value);
        lock (_syncLock)
        {
            foreach (int index in indexes)
            {
                _bits[index] = true;
            }
        }
    }

    /// <summary>
    /// 判断一个值是否可能存在。
    /// </summary>
    /// <param name="value">待判断值。</param>
    /// <returns>可能存在返回 <c>true</c>，确定不存在返回 <c>false</c>。</returns>
    public bool MightContain(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        int[] indexes = GetIndexes(value);
        lock (_syncLock)
        {
            foreach (int index in indexes)
            {
                if (!_bits[index])
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// 计算值对应的多个哈希位索引。
    /// </summary>
    /// <param name="value">待计算值。</param>
    /// <returns>位图索引数组。</returns>
    private int[] GetIndexes(string value)
    {
        byte[] input = Encoding.UTF8.GetBytes(value);
        byte[] hash = SHA256.HashData(input);
        int[] indexes = new int[_hashCount];
        for (int i = 0; i < _hashCount; i++)
        {
            int start = (i * 4) % (hash.Length - 3);
            int candidate = BitConverter.ToInt32(hash, start) & int.MaxValue;
            indexes[i] = candidate % _size;
        }

        return indexes;
    }
}


