using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Data;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.Pickers;
using OpticaPro.Models;
using OpticaPro.Services;
using System.IO; // Añadido para manejar archivos y directorios

namespace OpticaPro.Views
{
    // --- CONVERTIDORES PARA LA UI ---
    public class ImagePathConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is string path && !string.IsNullOrEmpty(path))
            {
                try
                {
                    // Buscamos la imagen en nuestra carpeta organizada de Perfiles
                    string fullPath = Path.Combine(UsersPage.GetProfilesFolder(), path);

                    if (File.Exists(fullPath))
                    {
                        return new BitmapImage(new Uri(fullPath));
                    }
                }
                catch { }
            }
            return null;
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }

    public class BoolToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return (bool)value ? new SolidColorBrush(Microsoft.UI.Colors.SeaGreen) : new SolidColorBrush(Microsoft.UI.Colors.Gray);
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }

    public class BoolToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => (bool)value ? "ACTIVO" : "INACTIVO";
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }

    // --- LÓGICA DE LA PÁGINA ---
    public sealed partial class UsersPage : Page
    {
        private ObservableCollection<AppUser> _usersList;
        private StorageFile _tempSelectedImage;

        public UsersPage()
        {
            this.InitializeComponent();
            _usersList = new ObservableCollection<AppUser>();
            LoadUsers();
        }

        // =========================================================================
        // SUBCARPETA ORGANIZADA: OpticaProData\Profiles
        // (Es pública y estática para que el ImagePathConverter también pueda usarla)
        // =========================================================================
        public static string GetProfilesFolder()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "Profiles");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            return folder;
        }

        private void LoadUsers()
        {
            LoadingRing.IsActive = true;
            _usersList.Clear();

            Task.Run(() =>
            {
                var users = UserRepository.GetAllUsers();

                this.DispatcherQueue.TryEnqueue(() =>
                {
                    foreach (var user in users) _usersList.Add(user);
                    FilterUsers(SearchBox.Text);
                    LoadingRing.IsActive = false;
                });
            });
        }

        private void FilterUsers(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                UserGridView.ItemsSource = _usersList;
                EmptyStatePanel.Visibility = _usersList.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                var filtered = _usersList.Where(u =>
                    u.FullName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    u.Username.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    u.Role.Contains(query, StringComparison.OrdinalIgnoreCase)
                ).ToList();

                UserGridView.ItemsSource = filtered;
                EmptyStatePanel.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            FilterUsers(sender.Text);
        }

        private async void BtnAddUser_Click(object sender, RoutedEventArgs e)
        {
            await ShowUserDialog(null);
        }

        private async void EditUser_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement btn && btn.Tag is AppUser user)
            {
                await ShowUserDialog(user);
            }
        }

        private async Task ShowUserDialog(AppUser userToEdit)
        {
            bool isEditing = userToEdit != null;
            _tempSelectedImage = null;

            StackPanel formPanel = new StackPanel { Spacing = 16, Width = 350 };

            Grid imageContainer = new Grid { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) };
            PersonPicture previewPic = new PersonPicture
            {
                Height = 80,
                Width = 80,
                DisplayName = isEditing ? userToEdit.FullName : "Nuevo Usuario"
            };

            // LECTURA INFALIBLE: Cargamos la imagen previa sin bloquear el archivo
            if (isEditing && !string.IsNullOrEmpty(userToEdit.ProfileImagePath))
            {
                try
                {
                    string fullPath = Path.Combine(GetProfilesFolder(), userToEdit.ProfileImagePath);
                    if (File.Exists(fullPath))
                    {
                        var file = await StorageFile.GetFileFromPathAsync(fullPath);
                        using (var stream = await file.OpenReadAsync())
                        {
                            var bmp = new BitmapImage();
                            await bmp.SetSourceAsync(stream);
                            previewPic.ProfilePicture = bmp;
                        }
                    }
                }
                catch { } // Ignoramos si la foto se borró manualmente de la carpeta
            }

            Button btnChangePhoto = new Button
            {
                Content = "Cambiar Foto",
                HorizontalAlignment = HorizontalAlignment.Center,
                FontSize = 11,
                Margin = new Thickness(0, 85, 0, 0)
            };

            btnChangePhoto.Click += async (s, e) =>
            {
                var file = await PickImageAsync();
                if (file != null)
                {
                    _tempSelectedImage = file;
                    using (var stream = await file.OpenReadAsync())
                    {
                        BitmapImage bmp = new BitmapImage();
                        await bmp.SetSourceAsync(stream);
                        previewPic.ProfilePicture = bmp;
                    }
                }
            };

            imageContainer.Children.Add(previewPic);
            imageContainer.Children.Add(btnChangePhoto);
            formPanel.Children.Add(imageContainer);

            TextBox txtFullname = new TextBox { Header = "Nombre Completo", PlaceholderText = "Ej. Juan Pérez", Text = isEditing ? userToEdit.FullName : "" };
            TextBox txtUsername = new TextBox { Header = "Usuario", PlaceholderText = "Ej. jperez", Text = isEditing ? userToEdit.Username : "" };

            PasswordBox txtPassword = new PasswordBox { Header = "Contraseña", PlaceholderText = "******" };
            if (isEditing)
            {
                txtPassword.Visibility = Visibility.Collapsed;
            }

            ComboBox cmbRole = new ComboBox { Header = "Rol del Sistema", HorizontalAlignment = HorizontalAlignment.Stretch };
            cmbRole.Items.Add("Admin");
            cmbRole.Items.Add("Optometrista");
            cmbRole.Items.Add("Vendedor");
            if (isEditing) cmbRole.SelectedItem = userToEdit.Role;
            else cmbRole.SelectedIndex = 2;

            ToggleSwitch swActive = new ToggleSwitch { Header = "Estado de la Cuenta", OnContent = "Activo", OffContent = "Inactivo", IsOn = isEditing ? userToEdit.IsActive : true };

            formPanel.Children.Add(txtFullname);
            formPanel.Children.Add(txtUsername);
            formPanel.Children.Add(txtPassword);
            formPanel.Children.Add(cmbRole);
            formPanel.Children.Add(swActive);

            ContentDialog dialog = new ContentDialog
            {
                Title = isEditing ? "Editar Usuario" : "Registrar Nuevo Personal",
                Content = formPanel,
                PrimaryButtonText = "Guardar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                if (string.IsNullOrWhiteSpace(txtFullname.Text) || string.IsNullOrWhiteSpace(txtUsername.Text) || cmbRole.SelectedItem == null)
                {
                    ShowMessage("Error", "El nombre, usuario y rol son obligatorios.");
                    return;
                }
                if (!isEditing && string.IsNullOrWhiteSpace(txtPassword.Password))
                {
                    ShowMessage("Error", "La contraseña es obligatoria para nuevos usuarios.");
                    return;
                }

                try
                {
                    AppUser finalUser = isEditing ? userToEdit : new AppUser();
                    finalUser.FullName = txtFullname.Text;
                    finalUser.Username = txtUsername.Text;
                    finalUser.Role = cmbRole.SelectedItem.ToString();
                    finalUser.IsActive = swActive.IsOn;

                    if (!isEditing)
                    {
                        var existing = UserRepository.GetUserByUsername(finalUser.Username);
                        if (existing != null)
                        {
                            ShowMessage("Error", "El nombre de usuario ya existe.");
                            return;
                        }
                        finalUser.Password = txtPassword.Password;
                    }

                    // COPIADO INFALIBLE HACIA LA CARPETA PROFILES (Usando Stream)
                    if (_tempSelectedImage != null)
                    {
                        string folder = GetProfilesFolder();
                        string newFileName = $"user_{DateTime.Now.Ticks}{_tempSelectedImage.FileType}";
                        string destPath = Path.Combine(folder, newFileName);

                        using (var stream = await _tempSelectedImage.OpenStreamForReadAsync())
                        using (var outStream = File.Create(destPath))
                        {
                            await stream.CopyToAsync(outStream);
                        }

                        // Guardamos SOLO EL NOMBRE en la base de datos
                        finalUser.ProfileImagePath = newFileName;
                    }

                    if (isEditing) UserRepository.UpdateUser(finalUser);
                    else UserRepository.AddUser(finalUser);

                    LoadUsers();
                    ShowMessage("Éxito", "Usuario guardado correctamente.");
                }
                catch (Exception ex)
                {
                    ShowMessage("Error", $"No se pudo guardar: {ex.Message}");
                }
            }
        }

        private async void ResetPass_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement btn && btn.Tag is AppUser user)
            {
                PasswordBox txtNewPass = new PasswordBox { Header = "Nueva Contraseña", PlaceholderText = "Mínimo 4 caracteres" };
                ContentDialog dialog = new ContentDialog
                {
                    Title = $"Resetear Clave: {user.Username}",
                    Content = txtNewPass,
                    PrimaryButtonText = "Cambiar",
                    CloseButtonText = "Cancelar",
                    XamlRoot = this.Content.XamlRoot
                };

                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    if (string.IsNullOrWhiteSpace(txtNewPass.Password)) return;

                    user.Password = txtNewPass.Password;
                    UserRepository.UpdateUser(user);
                    ShowMessage("Listo", "La contraseña ha sido actualizada.");
                }
            }
        }

        private async void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement btn && btn.Tag is AppUser user)
            {
                if (user.Username == SecurityService.CurrentUserName)
                {
                    ShowMessage("Acción Denegada", "No puedes eliminar tu propia cuenta mientras estás logueado.");
                    return;
                }

                ContentDialog dialog = new ContentDialog
                {
                    Title = "¿Eliminar Usuario?",
                    Content = $"Estás a punto de borrar a {user.FullName}. Esta acción es irreversible.",
                    PrimaryButtonText = "Sí, Eliminar",
                    CloseButtonText = "No",
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = this.Content.XamlRoot
                };

                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    UserRepository.DeleteUser(user.Id);
                    LoadUsers();
                }
            }
        }

        private async Task<StorageFile> PickImageAsync()
        {
            try
            {
                var picker = new FileOpenPicker();
                picker.ViewMode = PickerViewMode.Thumbnail;
                picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
                picker.FileTypeFilter.Add(".jpg");
                picker.FileTypeFilter.Add(".jpeg");
                picker.FileTypeFilter.Add(".png");

                var window = App.m_window ?? MainWindow.Current;
                if (window == null) return null;

                var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hWnd);

                return await picker.PickSingleFileAsync();
            }
            catch
            {
                return null;
            }
        }

        private async void ShowMessage(string title, string content)
        {
            await new ContentDialog
            {
                Title = title,
                Content = content,
                CloseButtonText = "Entendido",
                XamlRoot = this.Content.XamlRoot
            }.ShowAsync();
        }
    }
}