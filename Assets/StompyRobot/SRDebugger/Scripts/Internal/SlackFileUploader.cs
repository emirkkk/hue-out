using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace StompyRobot.SRDebugger.Scripts.Internal
{
    public static class SlackFileUploader
    {
        [System.Serializable]
        private class SlackUploadUrlResponse
        {
            public bool ok;
            public string upload_url;
            public string file_id;
            public string error;
            public string warning;
        }

        [System.Serializable]
        private class SlackCompleteUploadResponse
        {
            public bool ok;
            public string error;
            public string warning;
        }

        private static string GetContentType(string filename)
        {
            string ext = Path.GetExtension(filename).ToLowerInvariant();
            switch (ext)
            {
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".gif": return "image/gif";
                case ".txt": return "text/plain";
                case ".pdf": return "application/pdf";
                default: return "application/octet-stream";
            }
        }

        public static IEnumerator UploadImageCoroutine(byte[] imageData, string filename, string slackToken, string channelId, string initialComment)
        {
            Debug.Log($"[SlackUploader] Starting upload for '{filename}' ({imageData.Length} bytes) to channel '{channelId}'");

            // === Step 1: Get upload URL ===
            SlackUploadUrlResponse uploadUrlResponse = null;
            UnityWebRequest getUrlRequest = null;

            try
            {
                WWWForm getUrlForm = new WWWForm();
                getUrlForm.AddField("filename", filename);
                getUrlForm.AddField("length", imageData.Length.ToString());

                getUrlRequest = UnityWebRequest.Post("https://slack.com/api/files.getUploadURLExternal", getUrlForm);
                getUrlRequest.SetRequestHeader("Authorization", "Bearer " + slackToken);
                getUrlRequest.SetRequestHeader("Accept", "application/json");

                Debug.Log($"[SlackUploader] Step 1: Requesting upload URL...");
                yield return getUrlRequest.SendWebRequest();

                if (getUrlRequest.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[SlackUploader] Step 1: Network error: {getUrlRequest.error}");
                    Debug.LogError($"[SlackUploader] Response: {getUrlRequest.downloadHandler.text}");
                    yield break;
                }

                string responseText = getUrlRequest.downloadHandler.text;
                Debug.Log($"[SlackUploader] Step 1 Response: {responseText}");

                uploadUrlResponse = JsonUtility.FromJson<SlackUploadUrlResponse>(responseText);

                if (uploadUrlResponse == null || !uploadUrlResponse.ok)
                {
                    Debug.LogError($"[SlackUploader] Step 1: API error: {uploadUrlResponse?.error ?? "Unknown error"}");
                    yield break;
                }

                Debug.Log($"[SlackUploader] Step 1: Got upload URL for file ID {uploadUrlResponse.file_id}");
            }
            finally
            {
                if (getUrlRequest != null) getUrlRequest.Dispose();
            }

            // === Step 2: Upload file data ===
            UnityWebRequest uploadRequest = null;

            try
            {
                string contentType = GetContentType(filename);
                Debug.Log($"[SlackUploader] Step 2: Uploading {imageData.Length} bytes to {uploadUrlResponse.upload_url}");

                // Create the PUT request
                uploadRequest = new UnityWebRequest(uploadUrlResponse.upload_url, UnityWebRequest.kHttpVerbPUT)
                {
                    uploadHandler = new UploadHandlerRaw(imageData),
                    downloadHandler = new DownloadHandlerBuffer(),
                    timeout = 30
                };

                // Add critical headers
                uploadRequest.SetRequestHeader("Content-Type", contentType);
                uploadRequest.SetRequestHeader("Content-Length", imageData.Length.ToString());
                uploadRequest.SetRequestHeader("Authorization", "Bearer " + slackToken);
                uploadRequest.SetRequestHeader("Accept", "application/json");

                // IMPORTANT: Handle redirects manually
                uploadRequest.redirectLimit = 0; // Disable automatic redirect following

                // Add Slack-specific headers
                uploadRequest.SetRequestHeader("Slack-File-Id", uploadUrlResponse.file_id);
                uploadRequest.SetRequestHeader("Slack-Upload-Method", "external");

                yield return uploadRequest.SendWebRequest();

                // Check for redirect manually
                if (uploadRequest.responseCode == 302)
                {
                    string redirectUrl = uploadRequest.GetResponseHeader("Location");
                    Debug.LogWarning($"[SlackUploader] Step 2: Received 302 Redirect to: {redirectUrl}");

                    // You may want to handle the redirect here if needed
                    yield break; // Or implement redirect handling
                }

                if (uploadRequest.responseCode != 200)
                {
                    Debug.LogError($"[SlackUploader] Step 2: Upload failed with status {uploadRequest.responseCode}");
                    Debug.LogError($"[SlackUploader] Error: {uploadRequest.error}");
                    Debug.LogError($"[SlackUploader] Response: {uploadRequest.downloadHandler.text}");
                    yield break;
                }

                Debug.Log("[SlackUploader] Step 2: File upload successful");
            }
            finally
            {
                if (uploadRequest != null) uploadRequest.Dispose();
            }

            // === Step 3: Complete upload ===
            UnityWebRequest completeRequest = null;

            try
            {
                WWWForm completeForm = new WWWForm();
                string fileInfo = $"[{{\"id\":\"{uploadUrlResponse.file_id}\"}}]";
                completeForm.AddField("files", fileInfo);
                completeForm.AddField("channel_id", channelId);

                if (!string.IsNullOrEmpty(initialComment))
                {
                    completeForm.AddField("initial_comment", initialComment);
                }

                completeRequest = UnityWebRequest.Post("https://slack.com/api/files.completeUploadExternal", completeForm);
                completeRequest.SetRequestHeader("Authorization", "Bearer " + slackToken);
                completeRequest.SetRequestHeader("Accept", "application/json");

                Debug.Log($"[SlackUploader] Step 3: Completing upload...");
                yield return completeRequest.SendWebRequest();

                string completeResponse = completeRequest.downloadHandler.text;
                Debug.Log($"[SlackUploader] Step 3 Response: {completeResponse}");

                if (completeRequest.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[SlackUploader] Step 3: Network error: {completeRequest.error}");
                    yield break;
                }

                var response = JsonUtility.FromJson<SlackCompleteUploadResponse>(completeResponse);
                if (response == null || !response.ok)
                {
                    Debug.LogError($"[SlackUploader] Step 3: API error: {response?.error ?? "Unknown error"}");
                    yield break;
                }

                Debug.Log("[SlackUploader] Upload completed successfully!");
            }
            finally
            {
                if (completeRequest != null) completeRequest.Dispose();
            }
        }

        // Alternative simple upload method (single request)
        public static IEnumerator SimpleUpload(byte[] fileData, string filename, string slackToken, string channelId, string comment = "")
        {
            Debug.Log($"[SlackUploader] Starting simple upload for '{filename}'");

            WWWForm form = new WWWForm();
            form.AddBinaryData("file", fileData, filename, GetContentType(filename));
            form.AddField("channels", channelId);

            if (!string.IsNullOrEmpty(comment))
            {
                form.AddField("initial_comment", comment);
            }

            UnityWebRequest request = UnityWebRequest.Post("https://slack.com/api/files.upload", form);
            request.SetRequestHeader("Authorization", "Bearer " + slackToken);
            request.SetRequestHeader("Accept", "application/json");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[SlackUploader] Upload failed: {request.error}");
                Debug.LogError($"[SlackUploader] Response: {request.downloadHandler.text}");
            }
            else
            {
                Debug.Log($"[SlackUploader] Upload success: {request.downloadHandler.text}");
            }

            request.Dispose();
        }
    }
}