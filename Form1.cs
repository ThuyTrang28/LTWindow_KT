using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Article01
{
    public partial class Form1 : Form
    {
        // Chuỗi kết nối đến Database 'sale'
        string connStr = @"Data Source=LAPTOP-6EIPC5N4\SQLNEW;Initial Catalog=sale;Integrated Security=True;TrustServerCertificate=True";
        string currentImagePath = "";

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            SetupChucVuComboBox(); // 1. Nạp danh sách chức vụ
            SetupDataGridView();    // 2. Cấu hình các cột hiển thị
            LoadData();             // 3. Tải dữ liệu từ SQL
        }

        private void SetupChucVuComboBox()
        {
            cbChucVu.Items.Clear();
            cbChucVu.Items.AddRange(new string[] { "Giám đốc", "Trưởng phòng", "Kế toán", "Nhân viên", "Kỹ thuật" });
            cbChucVu.DropDownStyle = ComboBoxStyle.DropDownList;
            cbChucVu.SelectedIndex = 3; // Mặc định: Nhân viên
        }

        private void SetupDataGridView()
        {
            dgvNhanVien.Columns.Clear();
            dgvNhanVien.AutoGenerateColumns = false;
            dgvNhanVien.AllowUserToAddRows = false;

            // Cột Ảnh (Hiển thị thumbnail)
            DataGridViewImageColumn imgCol = new DataGridViewImageColumn();
            imgCol.Name = "colAnh";
            imgCol.HeaderText = "Ảnh";
            imgCol.ImageLayout = DataGridViewImageCellLayout.Zoom;
            imgCol.Width = 70;
            dgvNhanVien.Columns.Add(imgCol);

            // Các cột dữ liệu khớp với bảng SQL nhanvien
            dgvNhanVien.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "id", HeaderText = "Mã NV", Name = "id", Width = 80 });
            dgvNhanVien.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "name", HeaderText = "Họ Tên", Name = "name", FillWeight = 150 });
            dgvNhanVien.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "position", HeaderText = "Chức Vụ", Name = "position" });
            dgvNhanVien.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "phone", HeaderText = "SĐT", Name = "phone" });
            dgvNhanVien.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "dob", HeaderText = "Ngày Sinh", Name = "dob" });
            dgvNhanVien.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "gender", HeaderText = "Giới Tính", Name = "gender" });

            // Cột ẩn lưu đường dẫn ảnh
            dgvNhanVien.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "imagepath", Name = "imagepath", Visible = false });

            dgvNhanVien.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        private void LoadData()
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                try
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter("SELECT * FROM nhanvien", conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvNhanVien.DataSource = dt;

                    // Hiển thị hình ảnh lên Grid (Xử lý không khóa file)
                    foreach (DataGridViewRow row in dgvNhanVien.Rows)
                    {
                        string path = row.Cells["imagepath"].Value?.ToString();
                        if (!string.IsNullOrEmpty(path) && File.Exists(path))
                        {
                            row.Cells["colAnh"].Value = LoadImageSafe(path);
                        }
                    }
                }
                catch (Exception ex) { MessageBox.Show("Lỗi tải dữ liệu: " + ex.Message); }
            }
        }

        // Hàm hỗ trợ đọc ảnh để không bị lỗi "File is in use"
        private Image LoadImageSafe(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
            {
                return Image.FromStream(fs);
            }
        }

        private void btnChonAnh_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Images|*.jpg;*.png;*.jpeg";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    currentImagePath = ofd.FileName;
                    picNhanVien.Image = LoadImageSafe(currentImagePath);
                }
            }
        }

        private void btNew_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMaNV.Text))
            {
                MessageBox.Show("Vui lòng nhập Mã nhân viên!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                try
                {
                    string sql = "INSERT INTO nhanvien (id, name, position, phone, dob, gender, imagepath) VALUES (@id, @name, @pos, @phone, @dob, @gender, @img)";
                    SqlCommand cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@id", txtMaNV.Text);
                    cmd.Parameters.AddWithValue("@name", txtHoTen.Text);
                    cmd.Parameters.AddWithValue("@pos", cbChucVu.Text);
                    cmd.Parameters.AddWithValue("@phone", txtSDT.Text);
                    cmd.Parameters.AddWithValue("@dob", dtpNgaySinh.Value);
                    cmd.Parameters.AddWithValue("@gender", rbNam.Checked ? "Nam" : "Nữ");
                    cmd.Parameters.AddWithValue("@img", currentImagePath);

                    conn.Open();
                    cmd.ExecuteNonQuery();

                    LoadData();
                    MessageBox.Show("Thêm nhân viên mới thành công!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    btnReset_Click(sender, e);
                }
                catch (SqlException ex)
                {
                    // Kiểm tra mã lỗi trùng khóa chính (Primary Key)
                    if (ex.Number == 2627 || ex.Number == 2601)
                    {
                        MessageBox.Show($"Mã nhân viên '{txtMaNV.Text}' đã tồn tại trong hệ thống!\nVui lòng nhập mã khác.",
                                        "Lỗi trùng dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else
                    {
                        MessageBox.Show("Lỗi cơ sở dữ liệu: " + ex.Message, "Lỗi SQL", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Đã xảy ra lỗi: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void dgvNhanVien_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvNhanVien.Rows[e.RowIndex];
                txtMaNV.Text = row.Cells["id"].Value.ToString();
                txtHoTen.Text = row.Cells["name"].Value.ToString();
                cbChucVu.Text = row.Cells["position"].Value.ToString();
                txtSDT.Text = row.Cells["phone"].Value.ToString();
                dtpNgaySinh.Value = Convert.ToDateTime(row.Cells["dob"].Value);

                if (row.Cells["gender"].Value.ToString() == "Nam") rbNam.Checked = true;
                else rbNu.Checked = true;

                currentImagePath = row.Cells["imagepath"].Value?.ToString();
                if (!string.IsNullOrEmpty(currentImagePath) && File.Exists(currentImagePath))
                    picNhanVien.Image = LoadImageSafe(currentImagePath);
                else
                    picNhanVien.Image = null;

                txtMaNV.Enabled = false; // Không cho sửa khóa chính
            }
        }

        private void btEdit_Click(object sender, EventArgs e)
        {
            if (txtMaNV.Enabled) { MessageBox.Show("Vui lòng chọn nhân viên để sửa!"); return; }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                try
                {
                    string sql = "UPDATE nhanvien SET name=@name, position=@pos, phone=@phone, dob=@dob, gender=@gender, imagepath=@img WHERE id=@id";
                    SqlCommand cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@id", txtMaNV.Text);
                    cmd.Parameters.AddWithValue("@name", txtHoTen.Text);
                    cmd.Parameters.AddWithValue("@pos", cbChucVu.Text);
                    cmd.Parameters.AddWithValue("@phone", txtSDT.Text);
                    cmd.Parameters.AddWithValue("@dob", dtpNgaySinh.Value);
                    cmd.Parameters.AddWithValue("@gender", rbNam.Checked ? "Nam" : "Nữ");
                    cmd.Parameters.AddWithValue("@img", currentImagePath);

                    conn.Open();
                    cmd.ExecuteNonQuery();
                    LoadData();
                    MessageBox.Show("Cập nhật thành công!");
                }
                catch (Exception ex) { MessageBox.Show("Lỗi cập nhật: " + ex.Message); }
            }
        }

        private void btDelete_Click(object sender, EventArgs e)
        {
            if (txtMaNV.Enabled) return;

            if (MessageBox.Show("Xóa nhân viên này?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    SqlCommand cmd = new SqlCommand("DELETE FROM nhanvien WHERE id=@id", conn);
                    cmd.Parameters.AddWithValue("@id", txtMaNV.Text);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                    LoadData();
                    btnReset_Click(sender, e);
                    MessageBox.Show("Đã xóa!");
                }
            }
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            txtMaNV.Clear();
            txtHoTen.Clear();
            txtSDT.Clear();
            cbChucVu.SelectedIndex = 3;
            dtpNgaySinh.Value = DateTime.Now;
            rbNam.Checked = true;

            if (picNhanVien.Image != null)
            {
                picNhanVien.Image.Dispose();
                picNhanVien.Image = null;
            }
            currentImagePath = "";
            txtMaNV.Enabled = true;
            txtMaNV.Focus();
        }

        private void btRead_Click(object sender, EventArgs e) => LoadData();
        private void btExit_Click(object sender, EventArgs e) => Application.Exit();
    }
}