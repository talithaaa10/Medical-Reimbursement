using System.Net.Mail;

namespace MedicalReimbursement.Helpers
{
    public static class EmailSender
    {

        public static void sendEmail(string mailFrom, string senderName, string mailPassword, string mailTo, string cc
             , string subject, string conten, string attachment)
        {


            MailMessage msg = new MailMessage();
            msg.From = new MailAddress(mailFrom, senderName);
            msg.To.Add(mailTo.Replace(";", ","));
            if (cc != null)
                msg.CC.Add(cc.Replace(";", ","));

            msg.IsBodyHtml = true;
            msg.Subject = subject;
            msg.Body = conten;
            if (attachment != null)
            {
                Attachment attach = new Attachment(attachment);
                msg.Attachments.Add(attach);
            }

            SmtpClient SmtpClient = new SmtpClient();
            SmtpClient.Credentials = new System.Net.NetworkCredential(mailFrom, mailPassword);
            SmtpClient.Host = "smtp.office365.com";
            SmtpClient.Port = 587;
            SmtpClient.EnableSsl = true;
            SmtpClient.Send(msg);
        }

        public static bool SendEmail(string mailTo, string mailCC,
           string subjectMail, string contentMail, string senderMail,
           string senderName, string smtp, int port, string login, string password)
        {

            SmtpClient SmtpServer = new SmtpClient();
            MailMessage mail = new MailMessage();
            SmtpServer.Port = port;
            SmtpServer.Host = smtp;
            SmtpServer.UseDefaultCredentials = false;

            SmtpServer.Credentials = new System.Net.NetworkCredential(login, password);
            mail.From = new MailAddress(senderMail, senderName);
            SmtpServer.EnableSsl = true;
            mail.To.Add(mailTo.Replace(";", ","));
            if (mailCC != "")
            {
                mail.CC.Add(mailCC.Replace(";", ","));
            }
            mail.Subject = subjectMail;
            mail.IsBodyHtml = true;
            mail.Body = contentMail;
            SmtpServer.Send(mail);
            return true;

        }

        public static bool SendEmailMultiAttachment(string mailTo, string mailCC,
           string subjectMail, string contentMail, string senderMail,
           string senderName, string smtp, int port, string login, string password, List<string> attachment)
        {

            SmtpClient SmtpServer = new SmtpClient();
            MailMessage mail = new MailMessage();
            SmtpServer.Port = port;
            SmtpServer.Host = smtp;           

            try
            {
                SmtpServer.UseDefaultCredentials = false;

                SmtpServer.Credentials = new System.Net.NetworkCredential(login, password);
                mail.From = new MailAddress(senderMail, senderName);
                SmtpServer.EnableSsl = true;

                mail.To.Add(mailTo.Replace(";", ","));
                if (mailCC != "")
                {
                    mail.CC.Add(mailCC.Replace(";", ","));
                }
                mail.Subject = subjectMail;
                mail.IsBodyHtml = true;
                mail.Body = contentMail;

                foreach (var att in attachment)
                {
                    Attachment data = new Attachment(att);
                    mail.Attachments.Add(data);
                }
                SmtpServer.Send(mail);
                
                return true;
            }
            catch (Exception ex)
            {                
                throw new Exception(ex.GetBaseException().Message);
            }
            finally
            {
                // Dispose semua attachment & resources
                if (mail.Attachments != null)
                {
                    foreach (Attachment att in mail.Attachments)
                    {
                        att?.Dispose();
                    }
                    mail.Attachments.Clear();
                }
                mail?.Dispose();
                SmtpServer?.Dispose();
            }
        }

        public static async Task SendEmailAsync(string mailTo, string mailCC,
           string subjectMail, string contentMail, string senderMail,
           string senderName, string smtp, int port, string login, string password)
        {

            SmtpClient SmtpServer = new SmtpClient();
            MailMessage mail = new MailMessage();
            SmtpServer.Port = port;
            SmtpServer.Host = smtp;
            SmtpServer.UseDefaultCredentials = false;

            SmtpServer.Credentials = new System.Net.NetworkCredential(login, password); ;
            mail.From = new MailAddress(senderMail, senderName);
            SmtpServer.EnableSsl = true;
            mail.To.Add(mailTo.Replace(";", ","));
            if (mailCC != "")
            {
                mail.CC.Add(mailCC.Replace(";", ","));
            }
            mail.Subject = subjectMail;
            mail.IsBodyHtml = true;
            mail.Body = contentMail;
            await SmtpServer.SendMailAsync(mail);

        }

        public static bool SendEmailOffice365(string mailTo, string mailCC,
            string subjectMail, string contentMail, string senderMail,
           string senderName, string smtp, int port, string login, string password, string replyTo)
        {
            try
            {
                SmtpClient smtpClient = new SmtpClient(smtp, port);
                smtpClient.UseDefaultCredentials = false;
                smtpClient.EnableSsl = true;

                smtpClient.Credentials = new System.Net.NetworkCredential(login, password);

                // Create email message
                MailMessage message = new MailMessage();
                message.From = new MailAddress(senderMail, senderName);

                message.To.Add(mailTo.Replace(";", ","));
                if (mailCC != "")
                {
                    message.CC.Add(mailCC.Replace(";", ","));
                }

                message.Subject = subjectMail;

                message.IsBodyHtml = true;
                message.Body = contentMail;
                //smtpClient.Send(message);

                if (replyTo.IsNotEmpty())
                    message.ReplyToList.Add(replyTo);

                smtpClient.Send(message);
                

                return true;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.GetBaseException().Message);
            }


        }
    }
}
