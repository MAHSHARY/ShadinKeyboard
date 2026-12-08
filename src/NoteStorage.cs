using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ShadinKeyboard
{
    public class NoteItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public NoteItem()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = "নতুন নোট (New Note)";
            Content = string.Empty;
            CreatedAt = DateTime.Now;
            UpdatedAt = DateTime.Now;
        }

        public override string ToString()
        {
            return string.IsNullOrEmpty(Title) ? "Untitled Note" : Title;
        }
    }

    public static class NoteStorage
    {
        private static readonly string StorageDir;

        static NoteStorage()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            StorageDir = Path.Combine(appData, "ShadinKeyboard", "Notes");
            if (!Directory.Exists(StorageDir))
            {
                Directory.CreateDirectory(StorageDir);
            }
        }

        public static List<NoteItem> LoadAllNotes()
        {
            var notes = new List<NoteItem>();
            try
            {
                string[] files = Directory.GetFiles(StorageDir, "*.note");
                foreach (var file in files)
                {
                    try
                    {
                        var note = ReadNoteFile(file);
                        if (note != null)
                        {
                            notes.Add(note);
                        }
                    }
                    catch { }
                }
            }
            catch { }

            notes.Sort((a, b) => b.UpdatedAt.CompareTo(a.UpdatedAt));

            if (notes.Count == 0)
            {
                var welcome = new NoteItem
                {
                    Title = "স্বাধীন কীবোর্ডে স্বাগতম",
                    Content = "স্বাধীন কীবোর্ড (Shadin Keyboard) এ আপনাকে স্বাগতম!\n\n" +
                              "এটি একটি দ্রুত ও সহজ বাংলা কীবোর্ড সফটওয়্যার। এখানে আপনি যেকোনো অ্যাপে বাংলা লিখতে পারবেন, নোট সংরক্ষণ করতে পারবেন এবং বিজয় ক্লাসিক (SutonnyMJ) ও ইউনিকোড টেক্সট রূপান্তর করতে পারবেন।\n\n" +
                              "শর্টকাটসমূহ:\n" +
                              "• Ctrl + Alt + B : স্বাধীন ইউনিকোড (Shadin Unicode)\n" +
                              "• Ctrl + Alt + V : স্বাধীন ক্লাসিক (Shadin Classic / SutonnyMJ)\n" +
                              "• Ctrl + Alt + E : ইংরেজি (English)\n",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                SaveNote(welcome);
                notes.Add(welcome);
            }

            return notes;
        }

        public static void SaveNote(NoteItem note)
        {
            if (note == null) return;
            note.UpdatedAt = DateTime.Now;

            string filePath = Path.Combine(StorageDir, note.Id + ".note");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ID=" + note.Id);
            sb.AppendLine("TITLE=" + EscapeHeader(note.Title));
            sb.AppendLine("CREATED=" + note.CreatedAt.ToString("o"));
            sb.AppendLine("UPDATED=" + note.UpdatedAt.ToString("o"));
            sb.AppendLine("---CONTENT---");
            sb.Append(note.Content ?? string.Empty);

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        public static void DeleteNote(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            string filePath = Path.Combine(StorageDir, id + ".note");
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }

        private static NoteItem ReadNoteFile(string filePath)
        {
            string allText = File.ReadAllText(filePath, Encoding.UTF8);
            var note = new NoteItem();
            using (var reader = new StringReader(allText))
            {
                string line;
                bool readingContent = false;
                var contentBuilder = new StringBuilder();

                while ((line = reader.ReadLine()) != null)
                {
                    if (readingContent)
                    {
                        contentBuilder.AppendLine(line);
                        continue;
                    }

                    if (line == "---CONTENT---")
                    {
                        readingContent = true;
                        continue;
                    }

                    if (line.StartsWith("ID="))
                    {
                        note.Id = line.Substring(3);
                    }
                    else if (line.StartsWith("TITLE="))
                    {
                        note.Title = UnescapeHeader(line.Substring(6));
                    }
                    else if (line.StartsWith("CREATED="))
                    {
                        DateTime dt;
                        if (DateTime.TryParse(line.Substring(8), out dt))
                            note.CreatedAt = dt;
                    }
                    else if (line.StartsWith("UPDATED="))
                    {
                        DateTime dt;
                        if (DateTime.TryParse(line.Substring(8), out dt))
                            note.UpdatedAt = dt;
                    }
                }

                note.Content = contentBuilder.ToString().TrimEnd('\r', '\n');
            }

            return note;
        }

        private static string EscapeHeader(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("\r", "").Replace("\n", " ");
        }

        private static string UnescapeHeader(string s)
        {
            return s ?? string.Empty;
        }
    }
}
