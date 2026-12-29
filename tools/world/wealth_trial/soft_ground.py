# calmer earth for the square and the wooden quarter: less contrast, less orange (run after atlas3.py)
import os,shutil
from PIL import Image
D=os.environ['OUT'].rstrip('/')+'/'
if not os.path.exists(D+'dirt_d0.jpg'): shutil.copy(D+'dirt_d.jpg',D+'dirt_d0.jpg')
im=Image.open(D+'dirt_d0.jpg').convert('RGB'); flat=im.resize((8,8),Image.BOX).resize(im.size,Image.BICUBIC)
im=Image.blend(im,flat,.62); Image.blend(im,im.convert('L').convert('RGB'),.42).save(D+'dirt_d.jpg',quality=90)
