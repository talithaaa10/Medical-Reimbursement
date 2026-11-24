using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Helpers
{
    public static class StringEncryptor
    {
        public static string Encrypt(string text, string password = "hinomfgina")
        {
            try
            {
                byte[] Results;
                UTF8Encoding UTF8 = new UTF8Encoding();

                using (MD5 md5 = MD5.Create())
                {
                    byte[] TDESKey = md5.ComputeHash(UTF8.GetBytes(password));

                    using (TripleDES tripleDES = TripleDES.Create())
                    {
                        tripleDES.Key = TDESKey;
                        tripleDES.Mode = CipherMode.ECB;
                        tripleDES.Padding = PaddingMode.PKCS7;
                        byte[] DataToEncrypt = UTF8.GetBytes(text);

                        try
                        {
                            ICryptoTransform Encryptor = tripleDES.CreateEncryptor();
                            Results = Encryptor.TransformFinalBlock(DataToEncrypt, 0, DataToEncrypt.Length);
                        }
                        finally
                        {
                            tripleDES.Clear();
                            md5.Clear();
                        }
                    }
                }

                return Convert.ToBase64String(Results);
            }
            catch
            {
                return text;
            }
        }

        public static string Decrypt(string text, string password = "hinomfgina")
        {
            try
            {
                byte[] Results;
                UTF8Encoding UTF8 = new UTF8Encoding();

                using (MD5 md5 = MD5.Create())
                {
                    byte[] TDESKey = md5.ComputeHash(UTF8.GetBytes(password));

                    using (TripleDES tripleDES = TripleDES.Create())
                    {
                        tripleDES.Key = TDESKey;
                        tripleDES.Mode = CipherMode.ECB;
                        tripleDES.Padding = PaddingMode.PKCS7;
                        byte[] DataToDecrypt = Convert.FromBase64String(text);

                        try
                        {
                            ICryptoTransform Decryptor = tripleDES.CreateDecryptor();
                            Results = Decryptor.TransformFinalBlock(DataToDecrypt, 0, DataToDecrypt.Length);
                        }
                        finally
                        {
                            tripleDES.Clear();
                            md5.Clear();
                        }
                    }
                }

                return UTF8.GetString(Results);
            }
            catch
            {
                return text;
            }
        }
        
    }
}
