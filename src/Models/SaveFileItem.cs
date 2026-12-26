using System;
using System.ComponentModel;
using VanillaLocationMarkersRestore.Core;

namespace VanillaLocationMarkersRestore.Models
{
    public class SaveFileItem : INotifyPropertyChanged
    {
        private bool _isSelected;
        private string _status;
        private MarkerStats _stats;

        public event PropertyChangedEventHandler PropertyChanged;

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged("IsSelected");
                }
            }
        }

        public string FilePath { get; set; }
        public string FileName { get; set; }
        public DateTime LastModified { get; set; }

        public string LastModifiedText
        {
            get { return LastModified.ToString("yyyy-MM-dd HH:mm:ss"); }
        }

        public long SizeBytes { get; set; }

        public string SizeText
        {
            get
            {
                double mb = SizeBytes / (1024.0 * 1024.0);
                return string.Format("{0:F2} MB", mb);
            }
        }

        public string Status
        {
            get { return _status; }
            set
            {
                if (_status != value)
                {
                    _status = value;
                    OnPropertyChanged("Status");
                }
            }
        }

        public string StatusCode { get; set; }
        public int StatusCount { get; set; }

        public MarkerStats Stats
        {
            get { return _stats; }
            set
            {
                _stats = value;
                OnPropertyChanged("Stats");
            }
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
