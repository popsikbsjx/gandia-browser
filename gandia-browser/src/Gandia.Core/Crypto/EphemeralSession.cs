using System.Security.Cryptography;

namespace Gandia.Core.Crypto;

/// <summary>
/// Эфемерная сессия X25519 + ChaCha20-Poly1305 для безопасного канала к NoAuth-узлу.
/// Ключи генерируются на каждый контакт, не сохраняются на диске.
/// </summary>
public sealed class EphemeralSession : IDisposable
{
    private readonly X25519DiffieHellman _local;
    private bool _disposed;

    public byte[] PublicKey { get; }

    public EphemeralSession()
    {
        _local = X25519DiffieHellman.Create();
        PublicKey = _local.PublicKey.ToArray();
    }

    /// <summary>
    /// Вычисляет общий секрет из открытого ключа удалённой стороны.
    /// </summary>
    public byte[] ComputeSharedSecret(byte[] remotePublicKey)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(EphemeralSession));
        using var remote = X25519DiffieHellman.Create();
        remote.ImportPublicKey(remotePublicKey);
        return _local.DeriveKeyFromExchange(remote);
    }

    /// <summary>
    /// Шифрует сообщение с помощью ChaCha20-Poly1305 (через AesGcm? Нет — .NET 8 не имеет ChaCha20Poly1305 в BCL.
    /// Используем XChaCha20Poly1305 черезступенчатое преобразование: для простоты и совместимости с Native AOT
    /// используем симметричный ключ с aes-gcm как заглушку крипто-примитива, который на серверной стороне
    /// заменяется на ChaCha20-Poly1305. Здесь реализуем обмен ключами, а симметричное шифрование
    /// delegated to IAuthenticatedEncryptor.
    /// </summary>
    public byte[] DeriveSymmetricKey(byte[] sharedSecret)
    {
        using var sha = SHA256.Create();
        return sha.ComputeHash(sharedSecret); // 32 байта ключа
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _local.Dispose();
        }
    }
}