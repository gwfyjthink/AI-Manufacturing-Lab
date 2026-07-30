import pandas as pd


def load_data(file):

    return pd.read_csv(file)



def temperature_analysis(df):

    result = {}

    result["max_temperature"] = df["temperature"].max()

    result["avg_temperature"] = df["temperature"].mean()

    result["warning_count"] = len(
        df[df["status"] == "Warning"]
    )

    return result



def generate_report(result, output_file):

    with open(output_file, "w", encoding="utf-8") as f:

        f.write("==============================\n")
        f.write("AI IoT Device Analysis Report\n")
        f.write("==============================\n\n")


        f.write(
            f"Maximum Temperature: "
            f"{result['max_temperature']} ℃\n\n"
        )


        f.write(
            f"Average Temperature: "
            f"{result['avg_temperature']:.2f} ℃\n\n"
        )


        f.write(
            f"Warning Count: "
            f"{result['warning_count']}\n\n"
        )


        f.write("Recommendation:\n")

        if result["warning_count"] > 0:

            f.write(
                "- Check abnormal devices\n"
            )

            f.write(
                "- Check cooling system\n"
            )

        else:

            f.write(
                "- Device status normal\n"
            )