using Avalonia.Interactivity;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HoverSheet.Models;
using System;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Windows.Input;

namespace HoverSheet.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        [ObservableProperty] 
        private bool isPanelOpen;

        public MemoCollection MemoCollection { get; } = new();
        public AppSettings settings = new AppSettings();
        public ICommand AddMemoCommand { get; }
        public ICommand DeleteMemoCommand { get; }
        public event Action? SettingsRequested;

        private Memo? _selectedMemo;
        public Memo? SelectedMemo
        {
            get => _selectedMemo;
            set
            {
                if(SetProperty(ref _selectedMemo, value))
                {
                    LoadMemoContent();
                }
            }
        }

        [ObservableProperty]
        private string _memoContent = "";

        [ObservableProperty]
        private string folderPath = @"E:\HoverSheet";
        
        private const string DefaultFolderPath = @"E:\HoverSheet";
        
        private readonly string _settingsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HoverSheet");

        private readonly string _settingsFilePath;
        
        private string oldFolderPath = "";
        
        public MainWindowViewModel()
        {
            _settingsFilePath = Path.Combine(_settingsFolder, "settings.json");
            Directory.CreateDirectory(_settingsFolder);
            
            AddMemoCommand = new RelayCommand(AddMemo);
            DeleteMemoCommand = new RelayCommand(DeleteMemo);
            LoadSettings();
            LoadMemos();
            
            SelectedMemo = MemoCollection.Memos.FirstOrDefault(memo => memo.Id == settings.LastSelectedId);
        }
        private void AddMemo()
        {
            var memo = MemoCollection.AddMemo("");

            string filePath = Path.Combine(folderPath, $"{memo.Id}.txt");
            memo.Content = Path.GetFileName(filePath);
            File.Create(filePath).Dispose();
        }
        private void LoadMemos()
        {
            foreach (var filePath in Directory.GetFiles(folderPath, "*.txt"))
            {
                var memo = new Memo
                {
                    Id = Guid.Parse(Path.GetFileNameWithoutExtension(filePath)),
                    Content = Path.GetFileName(filePath)
                };

                MemoCollection.Memos.Add(memo);
            }
        }
        private void LoadMemoContent()
        {
            if(_selectedMemo == null)
            {
                _memoContent = "";
                OnPropertyChanged("MemoContent");
                return;
            }

            string filePath = Path.Combine(folderPath, $"{_selectedMemo.Id}.txt");
            _memoContent = File.ReadAllText(filePath);
            OnPropertyChanged("MemoContent");
        }

        private void LoadSettings()
        {
            if (!File.Exists(_settingsFilePath))
            {
                folderPath = DefaultFolderPath;
                return;
            }
            string jsonString = File.ReadAllText(_settingsFilePath);
            settings = JsonSerializer.Deserialize<AppSettings>(jsonString) ?? new AppSettings();
            folderPath = string.IsNullOrWhiteSpace(settings.FolderPath) ?  DefaultFolderPath : settings.FolderPath;
        }
        
        partial void OnMemoContentChanged(string value)
        {
            string filePath = Path.Combine(folderPath, $"{_selectedMemo.Id}.txt");
            File.WriteAllText(filePath, value);
        }
        private void DeleteMemo()
        {
            if(_selectedMemo != null)
            {
                File.Delete(Path.Combine(folderPath, $"{_selectedMemo.Id}.txt"));
                MemoCollection.RemoveMemo(_selectedMemo.Id);
            }
        }
        public void SelectPreviousMemo()
        {
            int selectedIndex = MemoCollection.Memos.IndexOf(_selectedMemo);
            int nextIndex = selectedIndex - 1;
            if(nextIndex >= 0)
            {
                SelectedMemo = MemoCollection.Memos[nextIndex];
            }
            SaveSettings();
        }
        public void SelectNextMemo()
        {
            int selectedIndex = MemoCollection.Memos.IndexOf(_selectedMemo);
            int nextIndex = selectedIndex + 1;
            if(nextIndex < MemoCollection.Memos.Count)
            {
                SelectedMemo = MemoCollection.Memos[nextIndex];
            }
            SaveSettings();
        }

        public void SaveSettings()
        {
            if (_selectedMemo != null)
            {
                settings.LastSelectedId = _selectedMemo.Id;
            }
            
            settings.FolderPath = folderPath;
                
            var options = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                WriteIndented = true 
            };
                
            string jsonString = JsonSerializer.Serialize(settings, options);
            File.WriteAllText(_settingsFilePath, jsonString);
        }

        public Guid LoadLastSelectedMemo()
        {
            if (!File.Exists(_settingsFilePath))
                return Guid.Empty;
            
            var options = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                WriteIndented = true 
            };
            
            string jsonString = File.ReadAllText(_settingsFilePath);
            AppSettings data = JsonSerializer.Deserialize<AppSettings>(jsonString, options);
            return data.LastSelectedId;
        }

        partial void OnFolderPathChanging(string value)
        {
            oldFolderPath = folderPath;
        }

        partial void OnFolderPathChanged(string value)
        {
            string newFolderPath = value;
            string[] files = Directory.GetFiles(oldFolderPath, "*.txt");
            Directory.CreateDirectory(newFolderPath);

            foreach (string file in files)
            {
                string fileName = Path.GetFileName(file);
                string newFilePath = Path.Combine(newFolderPath, fileName);

                if (File.Exists(newFilePath))
                {
                    folderPath = oldFolderPath;
                    return;
                }
            }

            foreach (string file in files)
            {
                string fileName = Path.GetFileName(file);
                string newFilePath = Path.Combine(newFolderPath, fileName);
                File.Move(file, newFilePath);
            }

            settings.FolderPath = value;
            SaveSettings();
        }
    }
}
