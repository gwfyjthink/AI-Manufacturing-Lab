# This is a sample Python script.
# import pandas as pd
from analysis.device_analysis import *
# Press Shift+F10 to execute it or replace it with your code.
# Press Double Shift to search everywhere for classes, files, tool windows, actions, and settings.

from ai.llm_assistant import *

def print_hi(name):
    # Use a breakpoint in the code line below to debug your script.
    print(f'Hi, {name}')  # Press Ctrl+F8 to toggle the breakpoint.


# Press the green button in the gutter to run the script.
if __name__ == '__main__':


    device_info = """
    设备:
    A001

    温度:
    75℃

    压力:
    1.5MPa

    状态:
    Warning
    """

    prompt = build_prompt(device_info)

    result = ask_ai(prompt)

    print(result)



# See PyCharm help at https://www.jetbrains.com/help/pycharm/




