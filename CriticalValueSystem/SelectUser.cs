using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ZL_BJCAAllinterface
{
    public partial class SelectUser : Form
    {
        public SelectUser()
        {
            InitializeComponent();
        }

        #region 窗体变量
        private DataTable dt;
        /// <summary>
        /// 程序集
        /// </summary>
        public DataTable Dt
        {
            get { return dt; }
            set { dt = value; }
        }

        private string user;
        /// <summary>
        /// 选择的人员
        /// </summary>
        public string User
        {
            get { return user; }
            set { user = value; }
        }


        #endregion

        private void Form1_Load(object sender, EventArgs e)
        {
            grdUser.MultiSelect = false;//不允许多行
            grdUser.SelectionMode = DataGridViewSelectionMode.FullRowSelect;//选择整行
            grdUser.ReadOnly = true; //只读表格
            grdUser.AllowUserToAddRows = false;//不允许新增行

            grdUser.DoubleClick += new EventHandler(grdUser_DoubleClick);
            grdUser.RowEnter += new DataGridViewCellEventHandler(grdUser_RowEnter);

            grdUser.DataSource = this.dt;
        }

        DataGridViewRow row = new DataGridViewRow();
        /// <summary>
        /// 获取选择的行
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void grdUser_RowEnter(object sender, DataGridViewCellEventArgs e)
        {
            row = grdUser.Rows[e.RowIndex];
        }

        /// <summary>
        /// 双击用户
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void grdUser_DoubleClick(object sender, EventArgs e)
        {
            this.user = row.Cells["colUser"].Value.ToString();
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}