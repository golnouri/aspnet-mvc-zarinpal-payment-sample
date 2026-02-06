[HttpPost]
public ActionResult AddCredit(int amount)
{
    if (amount <= 0)
    {
        TempData["Error"] = "Please enter a valid amount.";
        return View();
    }

    var gateway = new zarinPal.PaymentGatewayImplementationServicePortTypeClient();

    string authority;
    int result = gateway.PaymentRequest(
        "MERCHANT-ID",
        amount,
        "Account charge",
        User.Identity.Name,
        "09120000000",
        $"http://{Request.Url.Authority}/User/VerifyCredit",
        out authority
    );

    if (result == 100)
    {
        Session["payment_amount"] = amount;
        return Redirect("https://www.zarinpal.com/pg/StartPay/" + authority);
    }

    TempData["Error"] = "Payment gateway connection failed.";
    return View();
}
[HttpGet]
public ActionResult VerifyCredit(string Status, string Authority)
{
    if (string.IsNullOrEmpty(Status) || string.IsNullOrEmpty(Authority))
        return View("Error");

    int amount = Convert.ToInt32(Session["payment_amount"]);

    var gateway = new zarinPal.PaymentGatewayImplementationServicePortTypeClient();

    long refId;
    int result = gateway.PaymentVerification(
        "MERCHANT-ID",
        Authority,
        amount,
        out refId
    );

    if (result == 100 || result == 101)
    {
        using (var db = new Entities())
        {
            var email = User.Identity.Name;
            var user = db.Users.FirstOrDefault(u => u.Email == email);

            if (user != null)
            {
                user.Credit = (Convert.ToInt32(user.Credit) + amount).ToString();
                user.Code = refId.ToString();
                db.SaveChanges();
            }
        }

        TempData["Success"] = "Payment successful.";
        return View("Success");
    }

    TempData["Error"] = "Payment failed.";
    return View("Error");
}
