using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using SAWEnitites;
using System.Web.Security;
using System.Linq.Expressions;
using SAWCMS.Models;

namespace SAWCMS.Controllers
{
    public class HomeController : Controller
    {
        public HomeController()
        {

        }
        public ActionResult Index()
        {
            ViewBag.Message = "Welcome to SAWCMS!";

            return View();
        }

        public ActionResult About()
        {
            return View();
        }

        public ActionResult Default()
        {
            SAWINFOEntities obj = new SAWINFOEntities();
            List<ContentManager> lstContentMgr = (List<ContentManager>)obj.SAW_GetCMSList().ToList();
            return View(lstContentMgr);
        }

        [HttpPost]
        public ActionResult DeleteContent(string cmsid)
        {
            SAWINFOEntities obj = new SAWINFOEntities();
            //obj.SAW_CMSDelete(Convert.ToInt32(cmsid));
            return RedirectToAction("CMSList");
        }

        [HttpPost]
        public ActionResult EditContent(string cmsid)
        {

            //IEnumerable<Summit> data = (IEnumerable<Summit>)Session["summits"];
            //Session["summits"] = data.Where(s => s.Name != name);
            Session["CMS_Page_Edit"] = cmsid;
            return RedirectToAction("CMSEdit");
        }

        public ActionResult CMSEdit()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Logon","Account");
            }
            ContentManager contmgr = new ContentManager();
            List<SelectListItem> lstRoles = new List<SelectListItem>();
            string[] roles = Roles.GetAllRoles();

            foreach (string s in roles)
            {
                SelectListItem item = new SelectListItem();
                item.Text = s; item.Value = s;
                if (contmgr.Role == item.Text)
                    item.Selected = true;
                lstRoles.Add(item);
            }
            lstRoles.Insert(0, new SelectListItem { Text = "--select--", Value = "-1" });

            if (Session["CMS_Page_Edit"] != null)
            {
                int id = System.Convert.ToInt32(Session["CMS_Page_Edit"]);
                SAWEnitites.SAWINFOEntities testdb = new SAWINFOEntities();
                //Response.Write("you selected : " + Session["CMS_Page_Edit"].ToString());
                var query = from content in testdb.ContentManagers
                            where content.CMSId.Equals(id)
                            select content;
                if (query != null)
                {
                    
                    contmgr = (ContentManager)query.ToList().ElementAt(0);
                    
                    contmgr.lstRoles = lstRoles;
                    return View(contmgr);

                }
            }
            contmgr.lstRoles = lstRoles;
            return View(contmgr);
        }

        [HttpPost]
        [ValidateInput(false)]
        public ActionResult SaveContent(ContentManager contMgr)
        {
            System.Data.Objects.ObjectParameter pageIdOut = new System.Data.Objects.ObjectParameter("pageIdOut", 0);
            SAWINFOEntities obj = new SAWINFOEntities();
            obj.SAW_SaveCMSPage(contMgr.CMSId,
                contMgr.PageName,
                contMgr.PageContent,
                contMgr.IsSubContent,
                "admin",
                DateTime.Now,
                contMgr.Role,
                pageIdOut);


            return RedirectToAction("CMSList");
        }

        [HttpPost]
        public ActionResult AddContent()
        {

            Session["CMS_Page_Edit"] = null;
            return RedirectToAction("CMSEdit");
        }

        [HttpPost]
        public JsonResult LoadData(string sidx, string sord, int page, int rows,
                bool _search, string searchField, string searchOper, string searchString)
        {

            SAWINFOEntities obj = new SAWINFOEntities();
            List<ContentManager> lstContentMgr = (List<ContentManager>)obj.SAW_GetCMSList().ToList();

            IQueryable<ContentManager> iqContentMgr = lstContentMgr.AsQueryable();
            var filteredContentMgr = iqContentMgr;
            if (_search)
            {
                filteredContentMgr = iqContentMgr.Where(e =>
                    (typeof(ContentManager).GetProperty(searchField).GetValue(e, null) == null) ? false :
                        typeof(ContentManager).GetProperty(searchField).GetValue(e, null)
                        .ToString().Contains(searchString));
            }

            // Sort the employee list
            var sortedContentMgr = SortIQueryable<ContentManager>(filteredContentMgr, sidx, sord);

            // Calculate the total number of pages
            var totalRecords = filteredContentMgr.Count();
            var totalPages = (int)Math.Ceiling((double)totalRecords / (double)rows);

            // Prepare the data to fit the requirement of jQGrid
            var data = (from e in sortedContentMgr
                        select new
                        {
                            CMSId = e.CMSId,
                            cell = new object[] { e.CMSId, e.PageName,
                             (e.ModifiedOn != null? e.ModifiedOn.ToString("MM/dd/yyyy HH:mm:ss"): "N/A")
                             
                            }
                        }).ToArray();

            // Send the data to the jQGrid
            var jsonData = new
            {
                total = totalPages,
                page = page,
                records = totalRecords,
                rows = data.Skip((page - 1) * rows).Take(rows)
            };

            return Json(jsonData);


          
        }

        // Utility method to sort IQueryable given a field name as "string"
        // May consider to put in a cental place to be shared
        private IQueryable<T> SortIQueryable<T>(IQueryable<T> data, string fieldName, string sortOrder)
        {
            if (string.IsNullOrWhiteSpace(fieldName)) return data;
            if (string.IsNullOrWhiteSpace(sortOrder)) return data;

            var param = Expression.Parameter(typeof(T), "i");
            Expression conversion = Expression.Convert(Expression.Property(param, fieldName), typeof(object));
            var mySortExpression = Expression.Lambda<Func<T, object>>(conversion, param);

            return (sortOrder == "desc") ? data.OrderByDescending(mySortExpression)
                : data.OrderBy(mySortExpression);
        }

        public ActionResult CMSList()
        {
            //ViewData["Message"] = "Welcome to ASP.NET MVC!";
            //if (!User.Identity.IsAuthenticated)
            //{
            //    return RedirectToAction("Logon", "Account");
            //}
            return View();
        }

        [HttpPost]
        public JsonResult LoadUserInfo(string sidx, string sord, int page, int rows,
               bool _search, string searchField, string searchOper, string searchString)
        {

            MembershipUserCollection memUserColl = Membership.GetAllUsers();
            List<MembershipUser> lstMemUser = new List<MembershipUser>();
            foreach (MembershipUser user in memUserColl)
            {
                lstMemUser.Add(user);
            }

            IQueryable<MembershipUser> iqMemUsers = lstMemUser.AsQueryable();
            var totalRecords = iqMemUsers.Count();
            var totalPages = (int)Math.Ceiling((double)totalRecords / (double)rows);

            var data = (from e in iqMemUsers
                        select new
                        {
                            UserName = e.UserName,
                            cell = new object[] { e.UserName, e.Email,e.IsApproved,                                
                             (e.CreationDate != null? e.CreationDate.ToString("MM/dd/yyyy HH:mm:ss"): "N/A"),
                              (e.LastLoginDate != null? e.LastLoginDate.ToString("MM/dd/yyyy HH:mm:ss"): "N/A")
                             
                            }
                        }).ToArray();

            // Send the data to the jQGrid
            var jsonData = new
            {
                total = totalPages,
                page = page,
                records = totalRecords,
                rows = data.Skip((page - 1) * rows).Take(rows)
            };

            return Json(jsonData);

        }

        public ActionResult UserMembership()
        {
            return View();
        }

        public PartialViewResult EditUser(string uname)
        {
            MembershipUser user = Membership.GetUser(uname);
            UserForEdit userForEdit = new UserForEdit();
            userForEdit.User = user;
            userForEdit.Roles = new List<MemberShipRole>();
            foreach (string s in Roles.GetAllRoles())
            {
                MemberShipRole role = new MemberShipRole();
                role.RoleName = s;
                role.UserInRole = Roles.IsUserInRole(uname, s);

                ((List<MemberShipRole>)userForEdit.Roles).Add(role);

            }
            return PartialView("_EditUser", userForEdit);
        }

        [HttpPost]
        [ValidateInput(false)]
        public ActionResult UpdateUser(FormCollection form)
        {
            //update user
            string uname = form["uname"];
            MembershipUser user = Membership.GetUser(uname);
            user.IsApproved = (form["User.IsApproved"].Contains("true")) ? true : false;
            user.Email = form["User.Email"];
            user.Comment = form["User.Comment"];

            Membership.UpdateUser(user);

            //update user roles

            foreach (string role in Roles.GetAllRoles())
            {
                //CheckBox c = ((CheckBox)i.Controls[1]);
                bool roleSelected = (form["chk_" + role].Contains("true")) ? true : false;

                if (roleSelected)
                {
                    if (!Roles.IsUserInRole(user.UserName, role))
                        Roles.AddUserToRole(user.UserName, role);
                }
                else
                {
                    if (Roles.IsUserInRole(user.UserName, role))
                        Roles.RemoveUserFromRole(user.UserName, role);
                }

            }            
            
            return RedirectToAction("UserMembership", "Home");
        }

        //[HttpPost]
        //[ValidateInput(false)]
        //public ActionResult UpdateUser()
        //{

        //    return RedirectToAction("UserMembership", "Home");
        //}

    }   
}
