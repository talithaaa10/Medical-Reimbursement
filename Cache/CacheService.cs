using Microsoft.Extensions.Caching.Memory;
using Newtonsoft.Json;
using StackExchange.Redis;

namespace MedicalReimbursement.Cache
{
    public class CacheService : ICacheService
    {
        private readonly IMemoryCache _memoryCache;
        private IDatabase _db;

        public CacheService(IMemoryCache memoryCache)
        {
            _memoryCache = memoryCache;
            ConfigureRedis();
        }

        private void ConfigureRedis()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(ConfigurationManager.AppSetting["RedisURL"]))
                {
                    _db = ConnectionHelper.Connection.GetDatabase();
                }
            }
            catch
            {
                _db = null;
            }
        }

        public T GetData<T>(string key)
        {
            if (_db != null)
            {
                try
                {
                    var value = _db.StringGet(key);
                    if (!string.IsNullOrEmpty(value))
                        return JsonConvert.DeserializeObject<T>(value);
                    return default;
                }
                catch { }
            }

            if (_memoryCache.TryGetValue(key, out string json) && !string.IsNullOrEmpty(json))
                return JsonConvert.DeserializeObject<T>(json);

            return default;
        }

        public bool SetData<T>(string key, T value, DateTimeOffset expirationTime)
        {
            var json = JsonConvert.SerializeObject(value);
            if (_db != null)
            {
                try
                {
                    TimeSpan expiryTime = expirationTime.DateTime.Subtract(DateTime.Now);
                    return _db.StringSet(key, json, expiryTime);
                }
                catch { }
            }

            _memoryCache.Set(key, json, expirationTime);
            return true;
        }

        public object RemoveData(string key)
        {
            if (_db != null)
            {
                try
                {
                    if (_db.KeyExists(key))
                        return _db.KeyDelete(key);
                }
                catch { }
            }

            _memoryCache.Remove(key);
            return true;
        }
    }
}
