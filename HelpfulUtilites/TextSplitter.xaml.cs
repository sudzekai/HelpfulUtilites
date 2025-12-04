using System.Windows.Controls;

namespace HelpfulUtilites
{
    /// <summary>
    /// Логика взаимодействия для TextSplitter.xaml
    /// </summary>
    public partial class TextSplitter : UserControl
    {
        public TextSplitter()
        {
            DataContext = new TextSplitterViewModel();
            InitializeComponent();
        }
    }
}
