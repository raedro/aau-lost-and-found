This folder stores uploaded item images.

- Files are saved here automatically by ItemsController.SaveImage()
  using Server.MapPath("~/Content/Uploads").
- Each file is given a unique GUID name (e.g. 9f3c...e1.jpg).
- The database (Items.ImagePath) stores the relative path only,
  e.g. ~/Content/Uploads/9f3c...e1.jpg
- Allowed types: .jpg, .jpeg, .png  (max 5 MB).
- If no image is uploaded, ~/Content/default-item.svg is shown instead.
