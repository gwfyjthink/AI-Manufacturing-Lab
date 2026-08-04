
from openai import OpenAI
from dotenv import load_dotenv
import os



def build_prompt(device_info):

    prompt = f"""

角色：
你是一名拥有20年经验的制造设备工程师。


任务：
根据设备数据分析异常原因。


设备信息：
{device_info}


请按照以下格式输出：

## 1. 异常判断

说明是否异常。


## 2. 可能原因

列出3个可能原因。


## 3. 风险等级

Low / Medium / High


## 4. 建议措施

给出具体改善行动。


## 5. 需要进一步检查的数据

列出需要采集的信息。

"""

    return prompt






load_dotenv()


client = OpenAI(
    api_key=os.getenv("DEEPSEEK_API_KEY"),
    base_url="https://api.deepseek.com"
)


def ask_ai(prompt):

    response = client.chat.completions.create(

        model="deepseek-chat",

        messages=[
            {
                "role": "system",
                "content": "你是一名资深制造设备工程师"
            },
            {
                "role": "user",
                "content": prompt
            }
        ]

    )


    return response.choices[0].message.content