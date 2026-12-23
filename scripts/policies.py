from reportlab.pdfgen.canvas import Canvas
from reportlab.lib.utils import simpleSplit
import pymupdf as pdf
for code,title,sections in [
('01','Delayed deliveries',[
('Check the delivery date','Check the expected date in My orders. If the parcel is marked Shipped and that date has passed, check the carrier tracking page and ask anyone who can accept parcels at your address.'),
('Request a carrier trace','Once a parcel is three calendar days overdue, ask Orbit support to open a carrier trace. Include your order number and the last tracking update. Our team will respond within two business days.'),
('Shipping fee review','After seven calendar days of delay you may request a shipping fee review. A support specialist checks the carrier record before deciding. A delay does not guarantee a refund or replacement.')]),
('02','Returns and exchanges',[
('Return window','Request a return within 21 calendar days of delivery. Items must be unused and complete with original accessories. Personalized products are excluded unless defective.'),
('Start a return','Open a support ticket with the order number, item name and reason. Wait for a return authorization and label before shipping. Never include payment card details.'),
('After inspection','Orbit reviews returned items within five business days of receipt. Approved refunds go to the original payment method. Exchanges depend on stock availability.')])]:
    path='docs/policies/Orbit-'+code+'.pdf'
    c=Canvas(path,pagesize=(595,842),invariant=1)
    c.setTitle(title)
    def label(x,y,size,s,color='#153641',font='Helvetica-Bold'):
        c.setFillColor(color); c.setFont(font,size); c.drawString(x,y,s)
    c.setFillColor('#10313B'); c.rect(0,635,595,207,fill=1,stroke=0)
    label(48,780,13,'ORBIT    /    CUSTOMER CARE                                      POLICY   '+code,'#97EBCE')
    label(48,690,36,title,'#FFFFFF')
    for i,(heading,body) in enumerate(sections):
        y=565-i*160
        label(48,y,12,'0'+str(i+1),'#087166')
        label(90,y,19,heading)
        for j,line in enumerate(simpleSplit(body,'Helvetica',13,452)):
            label(90,y-31-j*20,13,line,'#334F59','Helvetica')
    c.setStrokeColor('#B3CCC9'); c.line(48,90,546,90)
    label(48,60,10,'FICTIONAL DEMO POLICY     /     DEC 2026                                      1 OF 1','#087166')
    c.save()
    with pdf.open(path) as doc:
        assert sections[1][0] in doc[0].get_text()
        doc[0].get_pixmap(matrix=pdf.Matrix(.58,.58)).save('.local/'+code+'.png')
